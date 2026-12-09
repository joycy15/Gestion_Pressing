// =====================================================================
//  ProfilRole.cs  —  Les droits de chaque rôle (HÉRITAGE + POLYMORPHISME)
// ---------------------------------------------------------------------
//  Avant : des « if (role == ...) » dispersés partout.
//  Maintenant : une classe de base abstraite et une classe par rôle.
//  Chaque rôle sait lui-même ce qu'il a le droit de faire :
//      profil.Autorise(Caissier)   ->  vrai / faux selon la classe réelle.
//  Ajouter un rôle = ajouter une classe, sans toucher au code existant.
// =====================================================================

namespace Pressing.Models;

/// <summary>Droits d'un rôle d'employé (classe de base).</summary>
public abstract class ProfilRole
{
    /// <summary>Le rôle représenté par ce profil.</summary>
    public abstract RoleUtilisateur Role { get; }

    /// <summary>Vrai si ce profil peut faire une action réservée aux rôles <paramref name="requis"/>.</summary>
    public virtual bool Autorise(IReadOnlyCollection<RoleUtilisateur> requis) => requis.Contains(Role);

    /// <summary>Choisit la bonne classe pour un rôle (le seul endroit avec un « switch »).</summary>
    public static ProfilRole Pour(RoleUtilisateur role) => role switch
    {
        RoleUtilisateur.Administrateur => new ProfilAdministrateur(),
        RoleUtilisateur.Caissier => new ProfilCaissier(),
        RoleUtilisateur.Laveur => new ProfilLaveur(),
        RoleUtilisateur.Repasseur => new ProfilRepasseur(),
        RoleUtilisateur.Livreur => new ProfilLivreur(),
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Rôle inconnu.")
    };
}

/// <summary>Le gérant : a tous les droits.</summary>
public sealed class ProfilAdministrateur : ProfilRole
{
    public override RoleUtilisateur Role => RoleUtilisateur.Administrateur;
    public override bool Autorise(IReadOnlyCollection<RoleUtilisateur> requis) => true;
}

public sealed class ProfilCaissier : ProfilRole
{
    public override RoleUtilisateur Role => RoleUtilisateur.Caissier;
}

public sealed class ProfilLaveur : ProfilRole
{
    public override RoleUtilisateur Role => RoleUtilisateur.Laveur;
}

public sealed class ProfilRepasseur : ProfilRole
{
    public override RoleUtilisateur Role => RoleUtilisateur.Repasseur;
}

public sealed class ProfilLivreur : ProfilRole
{
    public override RoleUtilisateur Role => RoleUtilisateur.Livreur;
}
