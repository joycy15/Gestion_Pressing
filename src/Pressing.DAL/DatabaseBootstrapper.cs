using Npgsql;

namespace Pressing.DAL;

/// <summary>Initialise une base PostgreSQL à partir des scripts du dossier database.</summary>
public static class DatabaseBootstrapper
{
    public static string ConnexionAutomatique(string hote, int port, string utilisateur, string motDePasse)
    {
        var bases = ListerBases(hote, port, utilisateur, motDePasse);
        var priorites = bases.OrderBy(x => x.Equals("pressing_db", StringComparison.OrdinalIgnoreCase) ? 0 : x.Equals("Gestion_Pressing", StringComparison.OrdinalIgnoreCase) ? 1 : 2);
        foreach (var nomBase in priorites)
        {
            var chaine = new NpgsqlConnectionStringBuilder { Host = hote, Port = port, Database = nomBase, Username = utilisateur, Password = motDePasse, Timeout = 5 }.ConnectionString;
            try
            {
                using var connexion = new NpgsqlConnection(chaine);
                connexion.Open();
                using var commande = new NpgsqlCommand("SELECT to_regclass('public.utilisateur') IS NOT NULL", connexion);
                if ((bool)commande.ExecuteScalar()!) return chaine;
            }
            catch (NpgsqlException) { }
        }
        throw new InvalidOperationException("Aucune base PressiGest contenant la table utilisateur n'a ete trouvee sur PostgreSQL.");
    }

    public static IReadOnlyList<string> ListerBases(string hote, int port, string utilisateur, string motDePasse)
    {
        var chaine = new NpgsqlConnectionStringBuilder { Host = hote, Port = port, Database = "postgres", Username = utilisateur, Password = motDePasse, Timeout = 5 }.ConnectionString;
        using var connexion = new NpgsqlConnection(chaine);
        connexion.Open();
        using var commande = new NpgsqlCommand("SELECT datname FROM pg_database WHERE datistemplate = false ORDER BY datname", connexion);
        using var lecteur = commande.ExecuteReader();
        var bases = new List<string>();
        while (lecteur.Read()) bases.Add(lecteur.GetString(0));
        return bases;
    }

    public static bool Initialiser(string hote, int port, string utilisateur, string motDePasse, string nomBase, string dossierScripts, out string message)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(nomBase) || nomBase.Any(c => !(char.IsLetterOrDigit(c) || c == '_')))
                throw new InvalidOperationException("Le nom de la base doit contenir uniquement des lettres, chiffres et underscores.");

            var administrateur = new NpgsqlConnectionStringBuilder { Host = hote, Port = port, Database = "postgres", Username = utilisateur, Password = motDePasse, Timeout = 5 }.ConnectionString;
            using (var connexion = new NpgsqlConnection(administrateur))
            {
                connexion.Open();
                using var existe = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM pg_database WHERE datname = @nom)", connexion);
                existe.Parameters.AddWithValue("nom", nomBase);
                if (!(bool)existe.ExecuteScalar()!)
                {
                    using var creer = new NpgsqlCommand($"CREATE DATABASE \"{nomBase}\"", connexion);
                    creer.ExecuteNonQuery();
                }
            }

            var cible = new NpgsqlConnectionStringBuilder { Host = hote, Port = port, Database = nomBase, Username = utilisateur, Password = motDePasse, Timeout = 5 }.ConnectionString;
            using var basePressing = new NpgsqlConnection(cible); basePressing.Open();
            using var verifier = new NpgsqlCommand("SELECT to_regclass('public.utilisateur') IS NOT NULL", basePressing);
            var dejaInitialisee = (bool)verifier.ExecuteScalar()!;
            if (!dejaInitialisee)
            {
                ExecuterScript(basePressing, Path.Combine(dossierScripts, "01_creation_base.sql"));
                ExecuterScript(basePressing, Path.Combine(dossierScripts, "02_donnees_test.sql"));
            }
            message = dejaInitialisee ? "Connexion établie : la base existe déjà." : "Base créée et données de test chargées.";
            return true;
        }
        catch (Exception ex) { message = ErreurBase.Message(ex); return false; }
    }

    private static void ExecuterScript(NpgsqlConnection connexion, string chemin)
    {
        if (!File.Exists(chemin)) throw new FileNotFoundException($"Script SQL introuvable : {chemin}");
        using var commande = new NpgsqlCommand(File.ReadAllText(chemin), connexion) { CommandTimeout = 60 };
        commande.ExecuteNonQuery();
    }
}
