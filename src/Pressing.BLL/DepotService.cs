// =====================================================================
//  DepotService.cs  —  Nouveau dépôt   (partie Membre 3, comptoir)
// ---------------------------------------------------------------------
//  Une commande = un client + des vêtements, CHAQUE vêtement avec SON
//  service (une commande peut donc mélanger lavage, express, à sec et
//  repassage seul). Le prix de chaque ligne vient de la grille de tarifs
//  (vêtement × service) et est copié dans la commande (RG4).
//
//  Calculé par la base à l'enregistrement :
//    - numéro de ticket ;
//    - date prévue = dépôt + délai le PLUS LONG des services choisis ;
//    - circuit : tout en « repassage seul » -> directement au repasseur,
//      sinon la commande passe d'abord par le laveur ;
//    - express (prioritaire) dès qu'un vêtement est en lavage express ;
//    - total = vêtements + frais de livraison ; statut de paiement.
//
//  Le calcul fait ici (TotalEstime, DatePrevue) sert seulement à
//  l'affichage PENDANT la saisie.
// =====================================================================

using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Préparation et enregistrement d'un dépôt.</summary>
public static class DepotService
{
    /// <summary>Services proposés au dépôt (actifs).</summary>
    public static List<Service> Services() => CatalogueRepository.ListerServices(actifsSeulement: true);

    /// <summary>Vêtements proposés pour un service, avec leur prix.</summary>
    public static List<Tarif> TarifsDuService(int idService) => CatalogueRepository.ListerTarifsDuService(idService);

    /// <summary>Frais de livraison par défaut (paramètre FraisLivraison).</summary>
    public static int FraisLivraisonParDefaut() =>
        Math.Max(0, ParametreRepository.LireEntier(Parametre.FraisLivraison, 1000));

    /// <summary>Crée une ligne « quantité × vêtement » pour un service, au prix de la grille.</summary>
    public static LigneCommande CreerLigne(Tarif tarif, int quantite, string? observation) => new()
    {
        IdTypeVetement = tarif.IdTypeVetement,
        LibelleVetement = tarif.NomVetement,
        IdService = tarif.IdService,
        NomService = tarif.NomService,
        PrixUnitaire = tarif.Prix,
        Quantite = Math.Max(1, quantite),
        Observation = string.IsNullOrWhiteSpace(observation) ? null : observation.Trim()
    };

    /// <summary>Total affiché pendant la saisie : vêtements + frais si livraison.</summary>
    public static int TotalEstime(IEnumerable<LigneCommande> lignes, ModeRecuperation mode, int frais) =>
        lignes.Sum(l => l.SousTotal) + (mode == ModeRecuperation.Livraison ? Math.Max(0, frais) : 0);

    /// <summary>Date prévue affichée pendant la saisie : aujourd'hui + délai le plus long.</summary>
    public static DateTime DatePrevue(IEnumerable<LigneCommande> lignes, IEnumerable<Service> services)
    {
        var delais = lignes.Select(l => services.FirstOrDefault(s => s.IdService == l.IdService)?.DelaiJours ?? 0);
        return DateTime.Today.AddDays(delais.DefaultIfEmpty(0).Max());
    }

    /// <summary>Vrai si tous les vêtements sont en « repassage seul » (commande envoyée au repasseur).</summary>
    public static bool ToutEnRepassageSeul(IEnumerable<LigneCommande> lignes, IEnumerable<Service> services) =>
        lignes.Any() && lignes.All(l => services.FirstOrDefault(s => s.IdService == l.IdService)?.Circuit == Circuit.RepassageSeul);

    /// <summary>
    /// Enregistre le dépôt (commande + lignes + avance) en une seule transaction.
    /// Renvoie la commande complète (ticket, date prévue, total) pour imprimer le ticket.
    /// </summary>
    public static Resultat<Commande> Enregistrer(
        Client? client,
        IList<LigneCommande> lignes,
        ModeRecuperation mode,
        string? adresseLivraison,
        int? fraisLivraison,
        int avance,
        ModePaiement modeAvance)
    {
        if (!Session.APermis(RoleUtilisateur.Caissier))
            return Resultat<Commande>.Echec("Seuls le caissier et l'administrateur enregistrent les dépôts.");
        if (client is null || client.IdClient == 0)
            return Resultat<Commande>.Echec("Choisissez d'abord le client.");
        if (lignes.Count == 0)
            return Resultat<Commande>.Echec("Ajoutez au moins un vêtement.");
        if (lignes.Any(l => l.Quantite <= 0))
            return Resultat<Commande>.Echec("Chaque quantité doit être supérieure à zéro.");

        string? adresse = mode == ModeRecuperation.Livraison
            ? (string.IsNullOrWhiteSpace(adresseLivraison) ? client.Adresse : adresseLivraison.Trim())
            : null;
        if (mode == ModeRecuperation.Livraison && string.IsNullOrWhiteSpace(adresse))
            return Resultat<Commande>.Echec("Pour une livraison, saisissez l'adresse (le client n'en a pas sur sa fiche).");

        int frais = mode == ModeRecuperation.Livraison ? Math.Max(0, fraisLivraison ?? FraisLivraisonParDefaut()) : 0;
        int total = TotalEstime(lignes, mode, frais);
        if (avance < 0)
            return Resultat<Commande>.Echec("L'avance ne peut pas être négative.");
        if (avance > total)
            return Resultat<Commande>.Echec($"L'avance ({Libelles.Fcfa(avance)}) dépasse le total ({Libelles.Fcfa(total)}).");

        var commande = new Commande
        {
            IdClient = client.IdClient,
            IdUtilisateur = Session.IdCourant,
            ModeRecuperation = mode,
            AdresseLivraison = adresse,
            FraisLivraison = mode == ModeRecuperation.Livraison ? frais : null,
            Lignes = lignes.ToList()
        };

        Paiement? paiement = avance > 0
            ? new Paiement { IdUtilisateur = Session.IdCourant, Montant = avance, ModePaiement = modeAvance, Moment = MomentPaiement.Depot }
            : null;

        try
        {
            CommandeRepository.Creer(commande, paiement);
            string suite = commande.Statut == StatutCommande.EnRepassage
                ? "envoyée directement au repasseur (repassage seul)"
                : "envoyée au laveur";
            if (mode == ModeRecuperation.Livraison)
                suite += " ; le livreur est prévenu";
            return Resultat<Commande>.Succes(commande, $"Commande {commande.NumeroTicket} enregistrée, {suite}.");
        }
        catch (Exception ex)
        {
            return Resultat<Commande>.Depuis(ex);
        }
    }
}
