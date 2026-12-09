// =====================================================================
//  Implementations.cs  —  Le QR code (QRCoder) et l'annuaire des clés (base)
// =====================================================================

using Pressing.DAL;
using QRCoder;

namespace Pressing.BLL.Recus;

/// <summary>Dessine les QR codes avec la bibliothèque QRCoder (image PNG, sans System.Drawing).</summary>
public sealed class GenerateurQrCoder : IGenerateurQr
{
    public byte[] GenererPng(string contenu, int pixelsParModule = 6)
    {
        using var generateur = new QRCodeGenerator();
        // Niveau M : le QR reste lisible même si le papier est un peu abîmé
        using QRCodeData donnees = generateur.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.M);
        using var rendu = new PngByteQRCode(donnees);
        return rendu.GetGraphic(pixelsParModule);
    }
}

/// <summary>L'annuaire des clés publiques : la table cle_signature de PostgreSQL.</summary>
public sealed class RegistreClesBase : IRegistreCles
{
    public void Publier(string idCle, string clePublique) =>
        CleSignatureRepository.Enregistrer(idCle, clePublique, Session.IdCourant == 0 ? null : Session.IdCourant);

    public string? Chercher(string idCle) => CleSignatureRepository.Lire(idCle);
}
