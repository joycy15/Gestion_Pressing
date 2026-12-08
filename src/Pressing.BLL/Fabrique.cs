// =====================================================================
//  Fabrique.cs  —  L'endroit où l'on « branche » les pièces ensemble
// ---------------------------------------------------------------------
//  C'est la SEULE classe qui connaît les implémentations concrètes
//  (SignataireEcdsa, QRCoder, la base…). Tout le reste du programme
//  demande « donne-moi le service des reçus » et l'utilise via ses
//  interfaces. Pour changer de technologie, on ne modifie qu'ici.
// =====================================================================

using Pressing.BLL.Recus;

namespace Pressing.BLL;

/// <summary>Assemble les services de l'application (« racine de composition »).</summary>
public static class Fabrique
{
    private static RecuService? _recus;

    /// <summary>Où la clé privée de signature de CE poste est gardée.</summary>
    public static string CheminCleSignature => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PressiGest", "signature.key");

    /// <summary>Le service d'émission et de vérification des reçus signés (créé au premier usage).</summary>
    public static RecuService Recus => _recus ??= new RecuService(
        SignataireEcdsa.ChargerOuCreer(CheminCleSignature),
        new VerificateurEcdsa(),
        new RegistreClesBase(),
        new GenerateurQrCoder());
}
