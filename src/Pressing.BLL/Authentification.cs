using System.Security.Cryptography;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

public static class Authentification
{
    public static Utilisateur? Connexion(string login, string motDePasse)
    {
        var utilisateur = UtilisateurRepository.TrouverParLogin(login);
        if (utilisateur is null || !utilisateur.Actif || !Verifier(motDePasse, utilisateur.MotDePasseHash, utilisateur.Sel))
            return null;
        Database.IdUtilisateurConnecte = utilisateur.IdUtilisateur;
        return utilisateur;
    }

    public static (string Hash, string Sel) CreerMotDePasse(string motDePasse)
    {
        byte[] sel = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(motDePasse, sel, 100_000, HashAlgorithmName.SHA256, 32);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(sel));
    }

    private static bool Verifier(string motDePasse, string hash, string sel)
    {
        try
        {
            byte[] attendu = Convert.FromBase64String(hash);
            byte[] selBytes = Convert.FromBase64String(sel);
            byte[] obtenu = Rfc2898DeriveBytes.Pbkdf2(motDePasse, selBytes, 100_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(attendu, obtenu);
        }
        catch (FormatException) { return false; }
    }
}
