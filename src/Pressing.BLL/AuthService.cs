// =====================================================================
//  AuthService.cs  —  Connexion et mot de passe   (partie Membre 2)
// ---------------------------------------------------------------------
//  RG13 : un compte désactivé ne peut pas se connecter.
//  Le message d'erreur est volontairement le même si le login n'existe
//  pas ou si le mot de passe est faux (on ne dit pas lequel est faux).
// =====================================================================

using Pressing.BLL.Securite;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Connexion des employés et changement de mot de passe.</summary>
public static class AuthService
{
    /// <summary>Vérifie l'identifiant et le mot de passe, puis ouvre la session.</summary>
    public static Resultat<Utilisateur> Connecter(string login, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(motDePasse))
            return Resultat<Utilisateur>.Echec("Saisissez votre identifiant et votre mot de passe.");

        try
        {
            Utilisateur? u = UtilisateurRepository.TrouverParLogin(login);

            if (u is null || !MotDePasse.Verifier(motDePasse, u.MotDePasseHash, u.Sel))
                return Resultat<Utilisateur>.Echec("Identifiant ou mot de passe incorrect.");

            if (!u.Actif)
                return Resultat<Utilisateur>.Echec("Ce compte est désactivé. Adressez-vous à l'administrateur.");

            Session.Ouvrir(u);
            return Resultat<Utilisateur>.Succes(u, $"Bienvenue {u.Nom}.");
        }
        catch (Exception ex)
        {
            return Resultat<Utilisateur>.Depuis(ex);
        }
    }

    /// <summary>L'employé connecté change son propre mot de passe.</summary>
    public static Resultat ChangerMotDePasse(string ancien, string nouveau, string confirmation)
    {
        try
        {
            Utilisateur moi = UtilisateurRepository.ParId(Session.IdCourant)
                              ?? throw new InvalidOperationException("Compte introuvable.");

            if (!MotDePasse.Verifier(ancien, moi.MotDePasseHash, moi.Sel))
                return Resultat.Echec("L'ancien mot de passe est incorrect.");
            if (nouveau.Length < MotDePasse.LongueurMinimale)
                return Resultat.Echec($"Le nouveau mot de passe doit faire au moins {MotDePasse.LongueurMinimale} caractères.");
            if (nouveau != confirmation)
                return Resultat.Echec("La confirmation ne correspond pas au nouveau mot de passe.");

            var (hash, sel) = MotDePasse.Hacher(nouveau);
            UtilisateurRepository.ChangerMotDePasse(moi.IdUtilisateur, hash, sel);
            return Resultat.Succes("Mot de passe modifié.");
        }
        catch (Exception ex)
        {
            return Resultat.Depuis(ex);
        }
    }

    /// <summary>Déconnexion.</summary>
    public static void Deconnecter() => Session.Fermer();
}
