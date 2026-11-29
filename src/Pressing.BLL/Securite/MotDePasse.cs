// =====================================================================
//  MotDePasse.cs  —  Hachage et vérification des mots de passe
// ---------------------------------------------------------------------
//  On ne stocke JAMAIS un mot de passe en clair. On stocke :
//    - un SEL : 16 octets aléatoires, différents pour chaque employé ;
//    - un HASH : PBKDF2-SHA256 (mot de passe + sel), 100 000 tours, 32 octets.
//  Les deux sont en Base64 dans la table utilisateur (mêmes réglages que
//  les comptes de test du script 02_donnees_test.sql).
//
//  Pour vérifier : on recalcule le hash avec le sel enregistré et on
//  compare en « temps constant » (FixedTimeEquals) pour ne rien laisser
//  deviner par la durée de la comparaison.
// =====================================================================

using System.Security.Cryptography;

namespace Pressing.BLL.Securite;

/// <summary>Hachage PBKDF2-SHA256 des mots de passe.</summary>
public static class MotDePasse
{
    private const int TailleSel = 16;          // octets
    private const int TailleHash = 32;         // octets
    private const int Iterations = 100_000;    // tours de calcul (ralentit les attaques)

    /// <summary>Nombre minimal de caractères demandé pour un mot de passe.</summary>
    public const int LongueurMinimale = 6;

    /// <summary>Calcule le hash et un nouveau sel pour un mot de passe.</summary>
    public static (string Hash, string Sel) Hacher(string motDePasse)
    {
        byte[] sel = RandomNumberGenerator.GetBytes(TailleSel);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(motDePasse, sel, Iterations, HashAlgorithmName.SHA256, TailleHash);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(sel));
    }

    /// <summary>Vrai si le mot de passe correspond au hash et au sel enregistrés.</summary>
    public static bool Verifier(string motDePasse, string hashBase64, string selBase64)
    {
        try
        {
            byte[] attendu = Convert.FromBase64String(hashBase64);
            byte[] sel = Convert.FromBase64String(selBase64);
            byte[] calcule = Rfc2898DeriveBytes.Pbkdf2(motDePasse, sel, Iterations, HashAlgorithmName.SHA256, TailleHash);
            return CryptographicOperations.FixedTimeEquals(attendu, calcule);
        }
        catch (FormatException)
        {
            return false;   // hash ou sel abîmé en base
        }
    }
}
