// =====================================================================
//  CleSignatureRepository.cs  —  L'annuaire des clés publiques (table cle_signature)
// ---------------------------------------------------------------------
//  Chaque poste qui signe des reçus publie ici SA clé publique (jamais la
//  clé privée). N'importe quel poste peut ensuite vérifier un reçu en
//  retrouvant la clé grâce à son empreinte (8 caractères).
//  Utilisé par : RegistreClesBase (BLL).
// =====================================================================

namespace Pressing.DAL;

/// <summary>Accès à la table cle_signature.</summary>
public static class CleSignatureRepository
{
    private static bool _tableVerifiee;

    /// <summary>Crée la table si elle n'existe pas encore (base créée avant l'ajout des reçus signés).</summary>
    private static void AssurerTable()
    {
        if (_tableVerifiee)
            return;
        Database.Executer(
            "CREATE TABLE IF NOT EXISTS cle_signature (" +
            "empreinte VARCHAR(16) PRIMARY KEY, cle_publique TEXT NOT NULL, " +
            "id_utilisateur INT REFERENCES utilisateur(id_utilisateur), " +
            "date_creation TIMESTAMP(0) NOT NULL DEFAULT LOCALTIMESTAMP(0))");
        _tableVerifiee = true;
    }

    /// <summary>Publie une clé publique. Sans effet si l'empreinte existe déjà.</summary>
    public static void Enregistrer(string empreinte, string clePublique, int? idUtilisateur)
    {
        AssurerTable();
        Database.Executer(
            "INSERT INTO cle_signature (empreinte, cle_publique, id_utilisateur) " +
            "VALUES (@empreinte, @cle, @utilisateur) ON CONFLICT (empreinte) DO NOTHING",
            Database.P("@empreinte", empreinte),
            Database.P("@cle", clePublique),
            Database.P("@utilisateur", idUtilisateur));
    }

    /// <summary>La clé publique (Base64) d'une empreinte, ou null si elle est inconnue.</summary>
    public static string? Lire(string empreinte)
    {
        AssurerTable();
        return Database.Scalaire("SELECT cle_publique FROM cle_signature WHERE empreinte = @empreinte",
                                 Database.P("@empreinte", empreinte)) as string;
    }
}
