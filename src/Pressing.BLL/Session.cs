// =====================================================================
//  Session.cs  —  L'employé connecté
// ---------------------------------------------------------------------
//  Après la connexion, Session.Ouvrir(...) retient l'employé et donne son
//  id à la DAL (Database.IdUtilisateurConnecte) : chaque modification en
//  base est ainsi signée dans l'historique des statuts.
//
//  Session.APermis(...) sert aux écrans ET aux services pour vérifier un
//  droit. L'administrateur a toujours tous les droits.
// =====================================================================

using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>L'employé actuellement connecté.</summary>
public static class Session
{
    /// <summary>L'employé connecté, ou null si personne.</summary>
    public static Utilisateur? Connecte { get; private set; }

    /// <summary>L'employé connecté ; erreur si personne ne l'est.</summary>
    public static Utilisateur Courant =>
        Connecte ?? throw new InvalidOperationException("Aucun employé n'est connecté.");

    /// <summary>Id de l'employé connecté (0 si personne).</summary>
    public static int IdCourant => Connecte?.IdUtilisateur ?? 0;

    /// <summary>Retient l'employé et le transmet à la base pour l'historique.</summary>
    public static void Ouvrir(Utilisateur utilisateur)
    {
        Connecte = utilisateur;
        Database.IdUtilisateurConnecte = utilisateur.IdUtilisateur;
    }

    /// <summary>Déconnexion.</summary>
    public static void Fermer()
    {
        Connecte = null;
        Database.IdUtilisateurConnecte = null;
    }

    /// <summary>
    /// Vrai si l'employé connecté a l'un des rôles donnés.
    /// L'administrateur a toujours le droit.
    /// </summary>
    public static bool APermis(params RoleUtilisateur[] roles) =>
        Connecte is not null &&
        (Connecte.Role == RoleUtilisateur.Administrateur || roles.Contains(Connecte.Role));
}
