// =====================================================================
//  SignataireEcdsa.cs  —  Signature numérique ECDSA (courbe P-256, SHA-256)
// ---------------------------------------------------------------------
//  COMMENT ÇA MARCHE (signature à clé publique) :
//    - une paire de clés : la clé PRIVÉE signe, la clé PUBLIQUE vérifie ;
//    - la clé privée reste sur ce poste, dans un fichier du profil Windows
//      (%LOCALAPPDATA%\PressiGest\signature.key). Elle n'est jamais dans la
//      base, ni sur GitHub, ni dans appsettings.json ;
//    - la clé publique est publiée dans la table cle_signature : tous les
//      postes peuvent vérifier un reçu, mais seul ce poste peut en signer.
//
//  Si le fichier n'existe pas (premier lancement), une nouvelle paire de
//  clés est créée automatiquement.
// =====================================================================

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Pressing.BLL.Recus;

/// <summary>Signe des textes avec une clé privée ECDSA P-256.</summary>
public sealed class SignataireEcdsa : ISignataire, IDisposable
{
    private readonly ECDsa _cle;

    public string IdCle { get; }
    public string ClePublique { get; }

    /// <summary>Construit un signataire à partir d'une clé ECDSA déjà prête.</summary>
    public SignataireEcdsa(ECDsa cle)
    {
        _cle = cle;
        byte[] publique = cle.ExportSubjectPublicKeyInfo();
        ClePublique = Convert.ToBase64String(publique);
        // L'empreinte = les 8 premiers caractères du SHA-256 de la clé publique
        IdCle = Convert.ToHexString(SHA256.HashData(publique))[..8];
    }

    /// <summary>
    /// Charge la clé privée du fichier, ou en crée une nouvelle si le fichier n'existe pas.
    /// </summary>
    public static SignataireEcdsa ChargerOuCreer(string cheminFichier)
    {
        ECDsa cle = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        if (File.Exists(cheminFichier))
        {
            byte[] pkcs8 = Convert.FromBase64String(File.ReadAllText(cheminFichier).Trim());
            cle.ImportPkcs8PrivateKey(pkcs8, out _);
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cheminFichier)!);
            File.WriteAllText(cheminFichier, Convert.ToBase64String(cle.ExportPkcs8PrivateKey()));
        }
        return new SignataireEcdsa(cle);
    }

    public string Signer(string donnees)
    {
        byte[] signature = _cle.SignData(Encoding.UTF8.GetBytes(donnees), HashAlgorithmName.SHA256);
        return Base64Url.EncodeToString(signature);   // sans « + / = » : sûr dans un QR code
    }

    public void Dispose() => _cle.Dispose();
}

/// <summary>Vérifie une signature ECDSA P-256 avec une clé publique.</summary>
public sealed class VerificateurEcdsa : IVerificateurSignature
{
    public bool Verifier(string donnees, string signature, string clePublique)
    {
        try
        {
            using ECDsa ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(clePublique), out _);
            return ecdsa.VerifyData(Encoding.UTF8.GetBytes(donnees),
                                    Base64Url.DecodeFromChars(signature),
                                    HashAlgorithmName.SHA256);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            // Signature ou clé mal formée : ce n'est pas un reçu authentique
            return false;
        }
    }
}
