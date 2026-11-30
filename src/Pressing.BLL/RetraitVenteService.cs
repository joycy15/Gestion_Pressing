// =====================================================================
//  RetraitVenteService.cs  —  Retrait et vente   (partie Membre 5)
// ---------------------------------------------------------------------
//  Retrait (RG12) : le caissier encaisse le reste ET valide « Retirée »
//  dans UNE transaction : si la base refuse, rien n'est enregistré.
//  Vente (RG15) : commande « Avertie » dont le délai de grâce est dépassé,
//  vendue par l'administrateur ; l'avance éventuelle n'est pas remboursée.
// =====================================================================

using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Retrait au comptoir et vente des commandes non retirées.</summary>
public static class RetraitVenteService
{
    /// <summary>Retrouve une commande par numéro de ticket ou téléphone du client.</summary>
    public static List<Commande> Chercher(string texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return new List<Commande>();
        Commande? parTicket = CommandeRepository.ParTicket(texte);
        if (parTicket is not null)
            return new List<Commande> { parTicket };
        return CommandeRepository.Rechercher(texte)
            .Where(c => c.Statut is StatutCommande.Prete or StatutCommande.Avertie)
            .ToList();
    }

    /// <summary>Encaisse « montant » (le reste) puis valide le retrait.</summary>
    public static Resultat Retirer(Commande c, int montant, ModePaiement mode)
    {
        if (!Session.APermis(RoleUtilisateur.Caissier))
            return Resultat.Echec("Le retrait est fait par le caissier ou l'administrateur.");
        if (c.Statut is not (StatutCommande.Prete or StatutCommande.Avertie))
            return Resultat.Echec($"Cette commande est « {Libelles.De(c.Statut)} » : elle ne peut pas être retirée.");
        if (montant != c.ResteAPayer)
            return Resultat.Echec($"Encaissez exactement le reste à payer : {Libelles.Fcfa(c.ResteAPayer)}.");

        Paiement? solde = montant > 0
            ? new Paiement { IdUtilisateur = Session.IdCourant, Montant = montant, ModePaiement = mode, Moment = MomentPaiement.Retrait }
            : null;
        try
        {
            CommandeRepository.Retirer(c.IdCommande, solde);
            return Resultat.Succes($"{c.NumeroTicket} retirée. Merci !");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    /// <summary>Commandes averties (toutes) : l'écran montre lesquelles peuvent être vendues.</summary>
    public static List<Commande> Averties() =>
        CommandeRepository.Rechercher(null, StatutCommande.Avertie);

    /// <summary>Commandes dont le délai de grâce est dépassé (vendables).</summary>
    public static List<Commande> Vendables() => CommandeRepository.AVendre();

    /// <summary>Date à partir de laquelle une commande avertie peut être vendue.</summary>
    public static DateTime? VentePossibleLe(Commande c) =>
        c.DateAvertissement?.Date.AddDays(ParametreRepository.LireEntier(Parametre.DelaiGraceJours, 7));

    /// <summary>Vente par l'administrateur, au prix obtenu.</summary>
    public static Resultat Vendre(Commande c, int prixVente)
    {
        if (!Session.APermis())
            return Resultat.Echec("Seul l'administrateur peut vendre une commande.");
        if (prixVente < 0)
            return Resultat.Echec("Le prix de vente ne peut pas être négatif.");
        DateTime? possible = VentePossibleLe(c);
        if (possible is null || DateTime.Today < possible.Value)
            return Resultat.Echec($"Délai de grâce en cours : vente possible à partir du {possible:dd/MM/yyyy}.");
        try
        {
            CommandeRepository.Vendre(c.IdCommande, prixVente);
            return Resultat.Succes($"{c.NumeroTicket} vendue {Libelles.Fcfa(prixVente)}.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }
}
