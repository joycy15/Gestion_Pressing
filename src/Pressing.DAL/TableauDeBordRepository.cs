using System.Data;

namespace Pressing.DAL;

public static class TableauDeBordRepository
{
    public static System.Data.DataTable CommandesRecentes() => Database.LireTable("""
        SELECT numero_ticket AS ticket, nom_client AS client, service, statut,
               montant_total::text || ' FCFA' AS total
        FROM vue_commande_solde ORDER BY date_depot DESC LIMIT 8
        """);
    public static DataTable Statuts() => Database.LireTable("""
        SELECT statut, COUNT(*)::int AS nombre FROM commande
        GROUP BY statut ORDER BY statut
        """);

    public static DataTable Indicateurs() => Database.LireTable("""
        SELECT
          (SELECT COUNT(*) FROM commande WHERE statut NOT IN ('Retiree','Livree','Vendue','Annulee'))::int AS commandes_actives,
          (SELECT COUNT(*) FROM client)::int AS clients,
          (SELECT COALESCE(SUM(montant), 0)::int FROM paiement WHERE date_paiement::date = CURRENT_DATE)::int AS encaisse_du_jour,
          (SELECT COUNT(*) FROM notification WHERE traitee = FALSE)::int AS alertes
        """);
}
