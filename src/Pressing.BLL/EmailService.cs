// =====================================================================
//  EmailService.cs  —  Emails automatiques   (partie Membre 5)
// ---------------------------------------------------------------------
//  Deux emails (RG14, RG16) :
//    - « Votre commande est prête »    : quand la commande passe à Prête ;
//    - « Avertissement de mise en vente » : 30 jours (paramètre) après Prête
//      sans retrait ni livraison ; la commande passe alors à Avertie.
//
//  Chaque tentative est notée dans le journal (table email_envoye).
//  En cas d'échec, la base crée une notification pour l'administrateur,
//  qui peut renvoyer l'email depuis l'écran « Notifications et emails ».
//
//  Réglages : serveur, port et adresse d'envoi dans la table parametre ;
//  le MOT DE PASSE uniquement dans appsettings.json (jamais en base, jamais sur GitHub).
//
//  TraiterAutomatiquementAsync() est lancé à l'ouverture de l'application
//  puis toutes les heures (voir MainWindow).
// =====================================================================

using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Pressing.BLL.Emails;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Envoi et journal des emails aux clients.</summary>
public static class EmailService
{
    /// <summary>Envoie un email pour une commande et note le résultat dans le journal.</summary>
    public static async Task<Resultat> EnvoyerAsync(Commande c, TypeEmail type, bool manuel)
    {
        string? erreur = null;
        try
        {
            string serveur = ParametreRepository.Lire(Parametre.SmtpServeur) ?? "smtp.gmail.com";
            int port = ParametreRepository.LireEntier(Parametre.SmtpPort, 587);
            string expediteur = ParametreRepository.Lire(Parametre.EmailExpediteur) ?? string.Empty;
            string nomPressing = ParametreRepository.Lire(Parametre.NomPressing) ?? "PressiGest";

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(nomPressing, expediteur));
            message.To.Add(new MailboxAddress(c.NomClient, c.EmailClient));
            // Polymorphisme : chaque type d'email a sa classe qui rédige sujet et texte
            GabaritEmail gabarit = GabaritEmail.Pour(type);
            ContexteEmail contexte = LireContexte(nomPressing);
            message.Subject = gabarit.Sujet(c, contexte);
            message.Body = new TextPart("plain") { Text = gabarit.Corps(c, contexte) };

            using var smtp = new SmtpClient { Timeout = 20000 };
            await smtp.ConnectAsync(serveur, port, SecureSocketOptions.StartTlsWhenAvailable);
            await smtp.AuthenticateAsync(expediteur, Configuration.MotDePasseEmail);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            erreur = ex.Message;   // pas d'Internet, mauvais mot de passe, adresse refusée...
        }

        try
        {
            EmailRepository.Enregistrer(new EmailEnvoye
            {
                IdCommande = c.IdCommande,
                Type = type,
                Destinataire = c.EmailClient,
                Resultat = erreur is null ? ResultatEmail.Envoye : ResultatEmail.Echec,
                Erreur = erreur,
                Manuel = manuel
            });
        }
        catch (Exception ex)
        {
            return Resultat.Depuis(ex);
        }

        return erreur is null
            ? Resultat.Succes($"Email envoyé à {c.EmailClient}.")
            : Resultat.Echec($"Email non envoyé : {erreur}");
    }

    /// <summary>Renvoi manuel par l'administrateur (après un échec).</summary>
    public static async Task<Resultat> RenvoyerAsync(int idCommande, TypeEmail type)
    {
        Commande? c = CommandeRepository.ParId(idCommande);
        if (c is null)
            return Resultat.Echec("Commande introuvable.");
        return await EnvoyerAsync(c, type, manuel: true);
    }

    /// <summary>
    /// Travail automatique (ouverture puis toutes les heures) :
    ///   1. renvoie les « commande prête » jamais partis ;
    ///   2. envoie les avertissements dus et passe ces commandes à Avertie ;
    ///   3. crée les notifications « À vendre » pour l'administrateur.
    /// </summary>
    public static async Task<string> TraiterAutomatiquementAsync()
    {
        int prets = 0, avertis = 0, echecs = 0, aVendre = 0;
        try
        {
            foreach (Commande c in CommandeRepository.PretesSansEmail())
            {
                if ((await EnvoyerAsync(c, TypeEmail.Pret, manuel: false)).Ok) prets++; else echecs++;
            }

            foreach (Commande c in CommandeRepository.AAvertir())
            {
                if ((await EnvoyerAsync(c, TypeEmail.Avertissement, manuel: false)).Ok)
                {
                    CommandeRepository.ChangerStatut(c.IdCommande, StatutCommande.Avertie);
                    avertis++;
                }
                else
                {
                    echecs++;
                }
            }

            aVendre = NotificationRepository.GenererAVendre();
        }
        catch (Exception ex)
        {
            return "Emails automatiques : " + ErreurBase.Message(ex);
        }
        return $"Emails automatiques : {prets} « prête », {avertis} avertissement(s), {echecs} échec(s), {aVendre} à vendre.";
    }

    /// <summary>Journal des emails (les plus récents d'abord).</summary>
    public static List<EmailEnvoye> Journal() => EmailRepository.ListerRecents();

    /// <summary>Lit les réglages du pressing utilisés dans les textes des emails.</summary>
    private static ContexteEmail LireContexte(string nomPressing) => new(
        nomPressing,
        ParametreRepository.Lire(Parametre.AdressePressing) ?? string.Empty,
        ParametreRepository.Lire(Parametre.TelephonePressing) ?? string.Empty,
        ParametreRepository.Lire(Parametre.HorairesPressing) ?? string.Empty,
        ParametreRepository.LireEntier(Parametre.DelaiAvertissementJours, 30),
        ParametreRepository.LireEntier(Parametre.DelaiGraceJours, 7));
}
