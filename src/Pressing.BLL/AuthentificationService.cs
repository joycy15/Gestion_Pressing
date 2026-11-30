using System.Security.Cryptography;
using System.Text;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Connexion des employés avec les mots de passe PBKDF2 stockés par la base.</summary>
public static class AuthentificationService
{
    private const int Iterations = 100_000;
    private const int LongueurHash = 32;

    public static Utilisateur? Authentifier(string? login, string? motDePasse)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(motDePasse))
            return null;

        var utilisateur = UtilisateurRepository.TrouverParLogin(login.Trim());
        if (utilisateur is null || !utilisateur.Actif || !VerifierMotDePasse(motDePasse, utilisateur.Sel, utilisateur.MotDePasseHash))
            return null;

        Database.IdUtilisateurConnecte = utilisateur.IdUtilisateur;
        return utilisateur;
    }

    public static void Deconnecter() => Database.IdUtilisateurConnecte = null;

    private static bool VerifierMotDePasse(string motDePasse, string selBase64, string hashBase64)
    {
        try
        {
            byte[] sel = Convert.FromBase64String(selBase64);
            byte[] hashAttendu = Convert.FromBase64String(hashBase64);
            byte[] hashRecu = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(motDePasse),
                sel,
                Iterations,
                HashAlgorithmName.SHA256,
                LongueurHash);

            return hashAttendu.Length == hashRecu.Length &&
                   CryptographicOperations.FixedTimeEquals(hashAttendu, hashRecu);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
