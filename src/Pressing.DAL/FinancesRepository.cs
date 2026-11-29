// =====================================================================
//  FinancesRepository.cs  —  Suivi financier du pressing (lecture seule)
// ---------------------------------------------------------------------
//  Toutes les sommes sont calculées par PostgreSQL pour une période
//  [du ; au] (dates incluses). En SQL on utilise « >= @du AND < @fin »
//  avec @fin = au + 1 jour, pour prendre toute la journée du dernier jour.
//
//  Les commandes annulées ne comptent jamais.
//  Utilisé par : FinanceService (BLL) → page Finances (administrateur).
// =====================================================================

using Pressing.Models;

namespace Pressing.DAL;

/// <summary>Bilan financier et journal des entrées d'argent.</summary>
public static class FinancesRepository
{
    /// <summary>Calcule le bilan complet de la période.</summary>
    public static BilanFinancier Bilan(DateTime du, DateTime au)
    {
        DateTime debut = du.Date;
        DateTime fin = au.Date.AddDays(1);
        var bilan = new BilanFinancier
        {
            Du = debut,
            Au = au.Date,
            ParMode = Enum.GetValues<ModePaiement>().ToDictionary(m => m, m => 0),
            ParMoment = Enum.GetValues<MomentPaiement>().ToDictionary(m => m, m => 0)
        };

        // 1. Paiements reçus, par mode et par moment
        foreach (var p in Database.LireListe(
                     "SELECT p.mode_paiement, p.moment, SUM(p.montant)::INT AS total, COUNT(*)::INT AS nb " +
                     "FROM paiement p JOIN commande c ON c.id_commande = p.id_commande " +
                     "WHERE c.statut <> 'Annulee' AND p.date_paiement >= @du AND p.date_paiement < @fin " +
                     "GROUP BY p.mode_paiement, p.moment",
                     r => (Mode: r.EnumDe<ModePaiement>("mode_paiement"), Moment: r.EnumDe<MomentPaiement>("moment"),
                           Total: r.Int("total"), Nb: r.Int("nb")),
                     Database.P("@du", debut), Database.P("@fin", fin)))
        {
            bilan.ParMode[p.Mode] += p.Total;
            bilan.ParMoment[p.Moment] += p.Total;
            bilan.Encaisse += p.Total;
            bilan.NbPaiements += p.Nb;
        }

        // 2. Ventes de vêtements non retirés
        // (LireListe car LireUn n'accepte que des classes ; une somme renvoie toujours 1 ligne)
        var ventes = Database.LireListe(
            "SELECT COUNT(*)::INT AS nb, COALESCE(SUM(prix_vente), 0)::INT AS total FROM commande " +
            "WHERE statut = 'Vendue' AND date_vente >= @du AND date_vente < @fin",
            r => (Nb: r.Int("nb"), Total: r.Int("total")),
            Database.P("@du", debut), Database.P("@fin", fin))[0];
        bilan.NbVentes = ventes.Nb;
        bilan.VentesVetements = ventes.Total;

        // 3. Facturé : commandes déposées pendant la période
        var facture = Database.LireListe(
            "SELECT COUNT(*)::INT AS nb, COALESCE(SUM(montant_total), 0)::INT AS total, " +
            "COALESCE(SUM(frais_livraison), 0)::INT AS frais FROM commande " +
            "WHERE statut <> 'Annulee' AND date_depot >= @du AND date_depot < @fin",
            r => (Nb: r.Int("nb"), Total: r.Int("total"), Frais: r.Int("frais")),
            Database.P("@du", debut), Database.P("@fin", fin))[0];
        bilan.NbCommandes = facture.Nb;
        bilan.Facture = facture.Total;
        bilan.FraisLivraison = facture.Frais;

        // 4. Facturé par service (chaque vêtement porte son service)
        bilan.ParService = Database.LireListe(
            "SELECT s.nom, SUM(l.quantite)::INT AS quantite, SUM(l.quantite * l.prix_unitaire)::INT AS total " +
            "FROM ligne_commande l " +
            "JOIN commande c ON c.id_commande = l.id_commande " +
            "JOIN service s ON s.id_service = l.id_service " +
            "WHERE c.statut <> 'Annulee' AND c.date_depot >= @du AND c.date_depot < @fin " +
            "GROUP BY s.nom ORDER BY total DESC",
            r => new MontantParLibelle { Libelle = r.Texte("nom"), Quantite = r.Int("quantite"), Montant = r.Int("total") },
            Database.P("@du", debut), Database.P("@fin", fin));

        // 5. Recettes jour par jour (un jour sans argent vaut 0)
        bilan.ParJour = Database.LireListe(
            "SELECT j::DATE AS jour, " +
            "COALESCE((SELECT SUM(p.montant) FROM paiement p JOIN commande c ON c.id_commande = p.id_commande " +
            "          WHERE c.statut <> 'Annulee' AND p.date_paiement::DATE = j::DATE), 0)::INT AS encaisse, " +
            "COALESCE((SELECT SUM(c.prix_vente) FROM commande c " +
            "          WHERE c.statut = 'Vendue' AND c.date_vente::DATE = j::DATE), 0)::INT AS ventes " +
            "FROM generate_series(@du::DATE, @fin::DATE - 1, INTERVAL '1 day') AS j ORDER BY 1",
            r => new RecetteDuJour { Jour = r.Date("jour"), Encaisse = r.Int("encaisse"), Ventes = r.Int("ventes") },
            Database.P("@du", debut), Database.P("@fin", fin));

        // 6. Reste à recevoir aujourd'hui (indépendant de la période)
        bilan.ResteARecevoir = Convert.ToInt32(Database.Scalaire(
            "SELECT COALESCE(SUM(GREATEST(reste_a_payer, 0)), 0)::INT FROM vue_commande_solde " +
            "WHERE statut NOT IN ('Annulee', 'Vendue')") ?? 0);

        return bilan;
    }

    /// <summary>Toutes les entrées d'argent de la période (paiements et ventes), les plus récentes d'abord.</summary>
    public static List<MouvementCaisse> Mouvements(DateTime du, DateTime au) =>
        Database.LireListe(
            "SELECT * FROM ( " +
            "  SELECT p.date_paiement AS date, c.numero_ticket, " +
            "         TRIM(cl.nom || ' ' || COALESCE(cl.prenom, '')) AS client, " +
            "         p.moment AS nature, p.mode_paiement AS mode, p.montant, u.nom AS employe " +
            "  FROM paiement p " +
            "  JOIN commande c ON c.id_commande = p.id_commande " +
            "  JOIN client cl ON cl.id_client = c.id_client " +
            "  JOIN utilisateur u ON u.id_utilisateur = p.id_utilisateur " +
            "  WHERE c.statut <> 'Annulee' AND p.date_paiement >= @du AND p.date_paiement < @fin " +
            "  UNION ALL " +
            "  SELECT c.date_vente, c.numero_ticket, " +
            "         TRIM(cl.nom || ' ' || COALESCE(cl.prenom, '')), 'Vente', '', c.prix_vente, " +
            "         COALESCE((SELECT u.nom FROM historique_statut h " +
            "                   JOIN utilisateur u ON u.id_utilisateur = h.id_utilisateur " +
            "                   WHERE h.id_commande = c.id_commande AND h.nouveau_statut = 'Vendue' " +
            "                   ORDER BY h.date_changement DESC LIMIT 1), '') " +
            "  FROM commande c JOIN client cl ON cl.id_client = c.id_client " +
            "  WHERE c.statut = 'Vendue' AND c.date_vente >= @du AND c.date_vente < @fin " +
            ") m ORDER BY date DESC",
            r => new MouvementCaisse
            {
                Date = r.Date("date"),
                NumeroTicket = r.Texte("numero_ticket"),
                Client = r.Texte("client"),
                Nature = Nature(r.Texte("nature")),
                Mode = r.Texte("mode") switch
                {
                    "" => string.Empty,
                    string m => Libelles.De(Enum.Parse<ModePaiement>(m))
                },
                Montant = r.Int("montant"),
                Employe = r.Texte("employe")
            },
            Database.P("@du", du.Date), Database.P("@fin", au.Date.AddDays(1)));

    /// <summary>Texte lisible de la nature d'une entrée d'argent.</summary>
    private static string Nature(string code) => code switch
    {
        "Depot" => "Avance au dépôt",
        "Retrait" => "Paiement au retrait",
        "Livraison" => "Paiement au livreur",
        "Vente" => "Vente de vêtements",
        _ => code
    };
}
