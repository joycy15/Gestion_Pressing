// =====================================================================
//  Abstractions.cs  —  Les « contrats » du reçu signé
// ---------------------------------------------------------------------
//  Une INTERFACE décrit CE QUE fait une classe, sans dire COMMENT.
//  Le RecuService ne connaît que ces contrats : il ne sait pas si la
//  signature est faite en ECDSA ou autrement, ni si le QR vient de
//  QRCoder ou d'une autre bibliothèque. On peut donc changer une
//  implémentation sans toucher au reste (principe ouvert/fermé et
//  inversion des dépendances), et tester chaque pièce séparément.
// =====================================================================

namespace Pressing.BLL.Recus;

/// <summary>Quelqu'un qui SIGNE : il possède une clé privée.</summary>
public interface ISignataire
{
    /// <summary>Empreinte courte de la clé publique : elle dit « avec quelle clé vérifier ».</summary>
    string IdCle { get; }

    /// <summary>La clé publique (Base64). Elle peut être partagée : elle ne permet que de VÉRIFIER.</summary>
    string ClePublique { get; }

    /// <summary>Signe un texte et renvoie la signature (Base64 « url »).</summary>
    string Signer(string donnees);
}

/// <summary>Quelqu'un qui VÉRIFIE une signature avec une clé publique.</summary>
public interface IVerificateurSignature
{
    /// <summary>Vrai si la signature correspond bien à ce texte et à cette clé publique.</summary>
    bool Verifier(string donnees, string signature, string clePublique);
}

/// <summary>L'annuaire des clés publiques (en base de données).</summary>
public interface IRegistreCles
{
    /// <summary>Publie une clé publique pour que n'importe quel poste puisse vérifier. Sans effet si elle y est déjà.</summary>
    void Publier(string idCle, string clePublique);

    /// <summary>Retrouve une clé publique par son empreinte, ou null si elle est inconnue.</summary>
    string? Chercher(string idCle);
}

/// <summary>Dessine un QR code.</summary>
public interface IGenerateurQr
{
    /// <summary>Renvoie l'image PNG du QR code qui contient ce texte.</summary>
    byte[] GenererPng(string contenu, int pixelsParModule = 6);
}
