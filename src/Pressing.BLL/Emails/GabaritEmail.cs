// =====================================================================
//  GabaritEmail.cs  —  Un gabarit par type d'email (POLYMORPHISME)
// ---------------------------------------------------------------------
//  Avant : EmailService contenait des « if (type == Pret) ... else ... ».
//  Maintenant : une classe abstraite et une classe par type d'email.
//  EmailService appelle gabarit.Sujet(...) et gabarit.Corps(...) sans
//  savoir de quel email il s'agit : c'est la classe réelle qui répond.
//  Nouveau type d'email = nouvelle classe, sans toucher à EmailService.
//  Ces classes ne lisent pas la base : elles reçoivent un ContexteEmail.
// =====================================================================

using Pressing.Models;

namespace Pressing.BLL.Emails;

/// <summary>Réglages du pressing utiles pour rédiger un email.</summary>
public sealed record ContexteEmail(
    string NomPressing, string Adresse, string Telephone, string Horaires,
    int DelaiAvertissementJours, int DelaiGraceJours);

/// <summary>Rédaction d'un type d'email (classe de base).</summary>
public abstract class GabaritEmail
{
    public abstract TypeEmail Type { get; }

    public abstract string Sujet(Commande c, ContexteEmail ctx);

    public abstract string Corps(Commande c, ContexteEmail ctx);

    /// <summary>Choisit le bon gabarit pour un type d'email.</summary>
    public static GabaritEmail Pour(TypeEmail type) => type switch
    {
        TypeEmail.Pret => new GabaritPret(),
        TypeEmail.Avertissement => new GabaritAvertissement(),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Type d'email inconnu.")
    };

    /// <summary>Phrase commune : ce qu'il reste à payer.</summary>
    protected static string PhraseReste(Commande c) =>
        c.ResteAPayer > 0 ? $"Reste à payer : {Libelles.Fcfa(c.ResteAPayer)}." : "Votre commande est entièrement payée.";
}

/// <summary>« Votre commande est prête ».</summary>
public sealed class GabaritPret : GabaritEmail
{
    public override TypeEmail Type => TypeEmail.Pret;

    public override string Sujet(Commande c, ContexteEmail ctx) =>
        $"{ctx.NomPressing} : votre commande {c.NumeroTicket} est prête";

    public override string Corps(Commande c, ContexteEmail ctx)
    {
        string retrait = c.EstALivrer
            ? $"Notre livreur va vous l'apporter à l'adresse : {c.AdresseLivraison}. Il vous appellera avant de passer."
            : $"Vous pouvez la retirer au pressing : {ctx.Adresse} ({ctx.Horaires}). " +
              $"Sans retrait sous {ctx.DelaiAvertissementJours} jours, vous recevrez un avertissement avant mise en vente.";
        return $"Bonjour {c.NomClient},\n\n" +
               $"Votre commande {c.NumeroTicket} ({c.Services}) est prête.\n{retrait}\n{PhraseReste(c)}\n\n" +
               $"Merci de votre confiance,\n{ctx.NomPressing} - {ctx.Telephone}";
    }
}

/// <summary>« Vos vêtements seront mis en vente ».</summary>
public sealed class GabaritAvertissement : GabaritEmail
{
    public override TypeEmail Type => TypeEmail.Avertissement;

    public override string Sujet(Commande c, ContexteEmail ctx) =>
        $"{ctx.NomPressing} : commande {c.NumeroTicket} non récupérée";

    public override string Corps(Commande c, ContexteEmail ctx)
    {
        DateTime limite = DateTime.Today.AddDays(ctx.DelaiGraceJours);
        return $"Bonjour {c.NomClient},\n\n" +
               $"Votre commande {c.NumeroTicket} est prête depuis le {c.DatePrete:dd/MM/yyyy} et n'a pas été récupérée.\n" +
               $"Sans retrait avant le {limite:dd/MM/yyyy}, les vêtements seront mis en vente ; " +
               "les sommes déjà versées ne seront pas remboursées.\n" +
               $"{PhraseReste(c)}\nAdresse : {ctx.Adresse} ({ctx.Horaires}).\n\n{ctx.NomPressing} - {ctx.Telephone}";
    }
}
