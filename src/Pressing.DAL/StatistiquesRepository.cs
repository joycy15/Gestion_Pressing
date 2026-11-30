// =====================================================================
//  StatistiquesRepository.cs  —  Chiffres du tableau de bord
// ---------------------------------------------------------------------
//  Lecture seule. Deux questions posées à la base :
//    1. Combien de commandes y a-t-il dans chaque statut ?
//    2. Combien a-t-on encaissé un jour donné, par mode de paiement ?
//       (vue vue_encaissements : les commandes annulées sont exclues)
//
//  Utilisé par : la page Tableau de bord.
// =====================================================================

using Pressing.Models;

namespace Pressing.DAL;

/// <summary>Chiffres du tableau de bord (lecture seule).</summary>
public static class StatistiquesRepository
{
    /// <summary>
    /// Nombre de commandes par statut. Tous les statuts sont présents dans
    /// le dictionnaire (0 si aucune commande).
    /// </summary>
    public static Dictionary<StatutCommande, int> CompterParStatut()
    {
        // On part de 0 pour chaque statut...
        var resultat = Enum.GetValues<StatutCommande>().ToDictionary(s => s, s => 0);

        // ...puis on remplit avec ce que la base renvoie
        foreach (var (statut, nombre) in Database.LireListe(
                     "SELECT statut, COUNT(*)::INT AS nombre FROM commande GROUP BY statut",
                     r => (Statut: r.EnumDe<StatutCommande>("statut"), Nombre: r.Int("nombre"))))
        {
            resultat[statut] = nombre;
        }
        return resultat;
    }

    /// <summary>Montant encaissé un jour donné, pour chaque mode de paiement (0 si rien).</summary>
    public static Dictionary<ModePaiement, int> EncaisseParMode(DateTime jour)
    {
        var resultat = Enum.GetValues<ModePaiement>().ToDictionary(m => m, m => 0);

        foreach (var (mode, montant) in Database.LireListe(
                     "SELECT mode_paiement, SUM(montant)::INT AS total FROM vue_encaissements " +
                     "WHERE jour = @jour GROUP BY mode_paiement",
                     r => (Mode: r.EnumDe<ModePaiement>("mode_paiement"), Montant: r.Int("total")),
                     Database.P("@jour", jour.Date)))
        {
            resultat[mode] = montant;
        }
        return resultat;
    }
}
