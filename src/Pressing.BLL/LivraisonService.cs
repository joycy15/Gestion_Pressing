// =====================================================================
//  LivraisonService.cs  —  Livraison à domicile   (partie Membre 4)
// ---------------------------------------------------------------------
//  RG20-RG24 :
//    - le livreur voit ses commandes dès le dépôt ;
//    - il part avec une commande Prête (ou Avertie) -> En livraison ;
//    - chez le client, il encaisse le reste PUIS valide Livrée
//      (refusé s'il reste à payer : PR003) — tout dans UNE transaction ;
//    - client absent : échec -> la commande revient Prête.
//    - avant le départ, le caissier peut changer retrait <-> livraison.
// =====================================================================

using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Actions du livreur et changements de mode de récupération.</summary>
public static class LivraisonService
{
    /// <summary>File du livreur : en route, puis prêtes, puis encore à l'atelier.</summary>
    public static List<Commande> File() => CommandeRepository.FileLivraison();

    /// <summary>Le livreur part (Prête / Avertie -> En livraison).</summary>
    public static Resultat Partir(Commande c)
    {
        if (!Session.APermis(RoleUtilisateur.Livreur))
            return Resultat.Echec("Seul le livreur (ou l'administrateur) part en livraison.");
        try
        {
            CommandeRepository.PartirEnLivraison(c.IdCommande);
            return Resultat.Succes($"{c.NumeroTicket} : en livraison.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    /// <summary>Remise au client : encaisse « montant » (le reste) puis valide Livrée.</summary>
    public static Resultat Livrer(Commande c, int montant, ModePaiement mode)
    {
        if (!Session.APermis(RoleUtilisateur.Livreur))
            return Resultat.Echec("Seul le livreur (ou l'administrateur) valide une livraison.");
        if (montant < 0)
            return Resultat.Echec("Le montant ne peut pas être négatif.");
        if (montant != c.ResteAPayer)
            return Resultat.Echec($"Encaissez exactement le reste à payer : {Libelles.Fcfa(c.ResteAPayer)}.");

        Paiement? solde = montant > 0
            ? new Paiement { IdUtilisateur = Session.IdCourant, Montant = montant, ModePaiement = mode, Moment = MomentPaiement.Livraison }
            : null;
        try
        {
            CommandeRepository.Livrer(c.IdCommande, solde);
            return Resultat.Succes($"{c.NumeroTicket} livrée.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    /// <summary>Client absent : la commande revient Prête au pressing.</summary>
    public static Resultat Echec(Commande c)
    {
        if (!Session.APermis(RoleUtilisateur.Livreur))
            return Resultat.Echec("Action réservée au livreur.");
        try
        {
            CommandeRepository.EchecLivraison(c.IdCommande);
            return Resultat.Succes($"{c.NumeroTicket} : échec noté, la commande revient « Prête ».");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    /// <summary>Le client change d'avis : retrait ou livraison, adresse, frais (null = paramètre).</summary>
    public static Resultat ModifierMode(Commande c, ModeRecuperation mode, string? adresse, int? frais)
    {
        if (!Session.APermis(RoleUtilisateur.Caissier))
            return Resultat.Echec("Action réservée au caissier ou à l'administrateur.");
        try
        {
            CommandeRepository.ModifierLivraison(c.IdCommande, mode, adresse, frais);
            return Resultat.Succes(mode == ModeRecuperation.Livraison
                ? "La commande sera livrée ; le total a été recalculé."
                : "Le client viendra au pressing ; les frais de livraison sont retirés.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }
}
