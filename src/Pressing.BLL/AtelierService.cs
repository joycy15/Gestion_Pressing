using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Règles de travail de l'atelier et de la livraison.</summary>
public static class AtelierService
{
    public static List<Commande> FileLavage() => CommandeRepository.FileLavage();
    public static List<Commande> FileRepassage() => CommandeRepository.FileRepassage();
    public static List<Commande> FileLivraison() => CommandeRepository.FileLivraison();
    public static List<Commande> Rechercher(string? texte) => CommandeRepository.Rechercher(texte);
    public static List<HistoriqueStatut> Historique(int idCommande) => HistoriqueRepository.ListerParCommande(idCommande);

    public static bool ChangerStatut(int idCommande, StatutCommande statut, RoleUtilisateur role)
    {
        bool autorise = statut switch
        {
            StatutCommande.EnLavage or StatutCommande.EnRepassage =>
                role is RoleUtilisateur.Laveur or RoleUtilisateur.Administrateur,
            StatutCommande.Prete =>
                role is RoleUtilisateur.Repasseur or RoleUtilisateur.Livreur or RoleUtilisateur.Administrateur,
            StatutCommande.EnLivraison =>
                role is RoleUtilisateur.Livreur or RoleUtilisateur.Administrateur,
            _ => role == RoleUtilisateur.Administrateur
        };

        if (!autorise)
            throw new UnauthorizedAccessException("Votre rôle ne permet pas cette action.");

        return CommandeRepository.ChangerStatut(idCommande, statut);
    }

    public static void ConfirmerLivraison(int idCommande, RoleUtilisateur role)
    {
        ExigerLivreurOuAdministrateur(role);
        Commande commande = CommandeRepository.ParId(idCommande)
            ?? throw new InvalidOperationException("Commande introuvable.");
        if (commande.ResteAPayer > 0)
            throw new InvalidOperationException($"Il reste {Libelles.Fcfa(commande.ResteAPayer)} à encaisser avant de confirmer la livraison.");

        CommandeRepository.Livrer(idCommande, null);
    }

    public static bool Annuler(int idCommande, RoleUtilisateur role)
    {
        if (role != RoleUtilisateur.Administrateur)
            throw new UnauthorizedAccessException("Seul l’administrateur peut annuler une commande.");
        return CommandeRepository.Annuler(idCommande);
    }

    private static void ExigerLivreurOuAdministrateur(RoleUtilisateur role)
    {
        if (role is not (RoleUtilisateur.Livreur or RoleUtilisateur.Administrateur))
            throw new UnauthorizedAccessException("Votre rôle ne permet pas de valider une livraison.");
    }
}
