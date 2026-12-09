// =====================================================================
//  AtelierService.cs  —  Lavage, repassage, suivi   (partie Membre 4)
// ---------------------------------------------------------------------
//  Laveur    : Déposée -> En lavage -> En repassage
//  Repasseur : En repassage -> Prête  (+ email « commande prête » au client,
//              + notification « Prête à livrer » au livreur si livraison)
//  Administrateur : annulation (RG17), avant retrait / départ / vente.
//
//  La base vérifie chaque passage (PR005) : un bouton appuyé deux fois
//  ou sur une commande déjà avancée renvoie un message clair.
// =====================================================================

using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Travail de l'atelier et suivi des commandes.</summary>
public static class AtelierService
{
    // ---------------------------- Files ----------------------------

    /// <summary>File du laveur : Déposée et En lavage, express d'abord.</summary>
    public static List<Commande> FileLavage() => CommandeRepository.FileLavage();

    /// <summary>File du repasseur : En repassage (lavées + repassage seul), express d'abord.</summary>
    public static List<Commande> FileRepassage() => CommandeRepository.FileRepassage();

    /// <summary>Recherche de commandes (texte + statut facultatif).</summary>
    public static List<Commande> Rechercher(string? texte, StatutCommande? statut) =>
        string.IsNullOrWhiteSpace(texte)
            ? CommandeRepository.Rechercher(null, statut)
            : RechercheFlexible.Filtrer(CommandeRepository.Rechercher(null, statut), texte,
                c => $"{c.NumeroTicket} {c.NomClient} {c.TelephoneClient}");

    /// <summary>Commande complète (lignes + paiements), ou null.</summary>
    public static Commande? Detail(int idCommande) => CommandeRepository.ParId(idCommande);

    /// <summary>Historique des statuts d'une commande.</summary>
    public static List<HistoriqueStatut> Historique(int idCommande) => HistoriqueRepository.ListerParCommande(idCommande);


    // ---------------------------- Actions ----------------------------

    /// <summary>Le laveur commence (Déposée -> En lavage).</summary>
    public static Resultat CommencerLavage(Commande c) =>
        Passer(c, StatutCommande.EnLavage, "Lavage commencé.", RoleUtilisateur.Laveur);

    /// <summary>Le laveur a fini (En lavage -> En repassage).</summary>
    public static Resultat TerminerLavage(Commande c) =>
        Passer(c, StatutCommande.EnRepassage, "Lavage terminé : la commande part au repassage.", RoleUtilisateur.Laveur);

    /// <summary>
    /// Le repasseur a fini (En repassage -> Prête), puis l'email « commande prête »
    /// part automatiquement. Si l'envoi échoue, l'administrateur est prévenu.
    /// </summary>
    public static async Task<Resultat> TerminerRepassageAsync(Commande c)
    {
        Resultat r = Passer(c, StatutCommande.Prete, "Commande prête.", RoleUtilisateur.Repasseur);
        if (!r.Ok)
            return r;

        Commande? aJour = CommandeRepository.ParId(c.IdCommande);
        if (aJour is null)
            return r;

        Resultat email = await EmailService.EnvoyerAsync(aJour, TypeEmail.Pret, manuel: false);
        string suite = email.Ok
            ? " Email envoyé au client."
            : " L'email n'a pas pu partir : l'administrateur est prévenu.";
        if (aJour.EstALivrer)
            suite += " Le livreur est prévenu.";
        return Resultat.Succes(r.Message + suite);
    }

    /// <summary>Annulation par l'administrateur (RG17).</summary>
    public static Resultat Annuler(Commande c)
    {
        if (!Session.APermis())
            return Resultat.Echec("Seul l'administrateur peut annuler une commande.");
        return Passer(c, StatutCommande.Annulee, $"Commande {c.NumeroTicket} annulée.");
    }

    /// <summary>Change le statut si l'employé en a le droit ; la base contrôle le reste.</summary>
    private static Resultat Passer(Commande c, StatutCommande nouveau, string message, params RoleUtilisateur[] roles)
    {
        if (roles.Length > 0 && !Session.APermis(roles))
            return Resultat.Echec("Cette action n'est pas autorisée pour votre rôle.");
        try
        {
            return CommandeRepository.ChangerStatut(c.IdCommande, nouveau)
                ? Resultat.Succes(message)
                : Resultat.Echec("Commande introuvable.");
        }
        catch (Exception ex)
        {
            return Resultat.Depuis(ex);
        }
    }
}
