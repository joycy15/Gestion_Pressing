using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

public static class DepotService
{
    public const string CleFraisLivraison = "FraisLivraison";
    public const int FraisLivraisonParDefaut = 1000;

    public static List<Service> ListerServicesActifs() =>
        CatalogueRepository.ListerServices(actifsSeulement: true);

    public static List<TypeVetement> ListerTypesVetementActifs() =>
        CatalogueRepository.ListerTypesVetement(actifsSeulement: true);

    public static int ObtenirFraisLivraisonParDefaut() =>
        Math.Max(0, ParametreRepository.LireEntier(CleFraisLivraison, FraisLivraisonParDefaut));

    public static int? ObtenirPrixUnitaire(int idTypeVetement, int idService) =>
        CatalogueRepository.Prix(idTypeVetement, idService);

    public static LigneCommande ConstruireLigne(
        TypeVetement typeVetement,
        Service service,
        int quantite,
        string? observation)
    {
        if (quantite <= 0)
            throw new ArgumentException("La quantité doit être supérieure à zéro.", nameof(quantite));

        int? prixGrille = CatalogueRepository.Prix(typeVetement.IdTypeVetement, service.IdService);
        if (!prixGrille.HasValue || prixGrille.Value < 0)
            throw new InvalidOperationException(
                $"Aucun tarif n'est configuré pour « {typeVetement.Libelle} » avec le service « {service.Nom} ».");

        return new LigneCommande
        {
            IdTypeVetement = typeVetement.IdTypeVetement,
            LibelleVetement = typeVetement.Libelle,
            Quantite = quantite,
            PrixUnitaire = prixGrille.Value,
            Observation = string.IsNullOrWhiteSpace(observation) ? null : observation.Trim()
        };
    }

    public static int CalculerTotalDepot(
        IEnumerable<LigneCommande> lignes,
        ModeRecuperation modeRecuperation,
        int? fraisLivraisonSaisis = null)
    {
        int totalVetements = lignes.Sum(l => l.Quantite * l.PrixUnitaire);
        if (modeRecuperation != ModeRecuperation.Livraison)
            return totalVetements;

        int frais = fraisLivraisonSaisis ?? ObtenirFraisLivraisonParDefaut();
        return totalVetements + Math.Max(0, frais);
    }

    public static DateTime CalculerDateRetraitPrevue(Service service, DateTime? dateDepot = null)
    {
        DateTime baseDate = dateDepot ?? DateTime.Now;
        int delaiJours = Math.Max(0, service.DelaiJours);
        return baseDate.AddDays(delaiJours);
    }

    public static string? ResoudreAdresseLivraison(Client client, ModeRecuperation mode, string? adresseSaisie)
    {
        if (mode != ModeRecuperation.Livraison)
            return null;

        if (!string.IsNullOrWhiteSpace(adresseSaisie))
            return adresseSaisie.Trim();

        if (!string.IsNullOrWhiteSpace(client.Adresse))
            return client.Adresse.Trim();

        return null;
    }

    public static (bool Succes, string Message, string? NumeroTicket) EnregistrerDepot(
        Client? client,
        Service? service,
        int idUtilisateur,
        ModeRecuperation modeRecuperation,
        string? adresseLivraisonSaisie,
        int? fraisLivraisonSaisis,
        IList<LigneCommande> lignes)
    {
        if (client is null || client.IdClient <= 0)
            return (false, "Veuillez sélectionner un client avant d'enregistrer le dépôt.", null);

        if (service is null || service.IdService <= 0)
            return (false, "Veuillez sélectionner un service.", null);

        if (idUtilisateur <= 0)
            return (false, "Utilisateur caissier invalide.", null);

        if (lignes is null || lignes.Count == 0)
            return (false, "Ajoutez au moins un vêtement à la commande.", null);

        if (lignes.Any(l => l.Quantite <= 0))
            return (false, "Chaque ligne de vêtement doit avoir une quantité supérieure à zéro.", null);

        string? adresseLivraison = ResoudreAdresseLivraison(client, modeRecuperation, adresseLivraisonSaisie);
        if (modeRecuperation == ModeRecuperation.Livraison && string.IsNullOrWhiteSpace(adresseLivraison))
            return (false, "Une adresse de livraison est obligatoire pour le mode Livraison.", null);

        int fraisLivraison = modeRecuperation == ModeRecuperation.Livraison
            ? Math.Max(0, fraisLivraisonSaisis ?? ObtenirFraisLivraisonParDefaut())
            : 0;

        var commande = new Commande
        {
            IdClient = client.IdClient,
            IdService = service.IdService,
            IdUtilisateur = idUtilisateur,
            ModeRecuperation = modeRecuperation,
            AdresseLivraison = adresseLivraison,
            FraisLivraison = fraisLivraison,
            DateDepot = DateTime.Now,
            DateRetraitPrevue = CalculerDateRetraitPrevue(service),
            Lignes = lignes.ToList()
        };

        commande.MontantTotal = CalculerTotalDepot(commande.Lignes, modeRecuperation, fraisLivraison);

        try
        {
            string numeroTicket = CommandeRepository.Creer(commande, avance: null);
            commande.NumeroTicket = numeroTicket;
            return (true, $"Dépôt enregistré. Ticket généré : {numeroTicket}.", numeroTicket);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur lors de l'enregistrement du dépôt : {ex.Message}", null);
        }
    }
}
