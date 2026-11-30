// =====================================================================
//  FinanceService.cs  —  Suivi financier (administrateur)
// ---------------------------------------------------------------------
//  - Bilan d'une période : recettes, encaissé, ventes de vêtements,
//    facturé par service, modes de paiement, reste à recevoir ;
//  - journal des entrées d'argent ;
//  - export du journal en fichier CSV (s'ouvre dans Excel).
//  Réservé à l'administrateur.
// =====================================================================

using System.Text;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Périodes proposées dans la page Finances.</summary>
public enum PeriodeFinance { Aujourdhui, SeptJours, CeMois, MoisDernier, CetteAnnee, Personnalisee }

public static class FinanceService
{
    /// <summary>Libellé d'une période pour la liste déroulante.</summary>
    public static string Libelle(PeriodeFinance p) => p switch
    {
        PeriodeFinance.Aujourdhui => "Aujourd'hui",
        PeriodeFinance.SeptJours => "7 derniers jours",
        PeriodeFinance.CeMois => "Ce mois-ci",
        PeriodeFinance.MoisDernier => "Le mois dernier",
        PeriodeFinance.CetteAnnee => "Cette année",
        _ => "Personnalisée"
    };

    /// <summary>Dates de début et de fin (incluses) d'une période.</summary>
    public static (DateTime Du, DateTime Au) Dates(PeriodeFinance p)
    {
        DateTime j = DateTime.Today;
        DateTime debutMois = new(j.Year, j.Month, 1);
        return p switch
        {
            PeriodeFinance.Aujourdhui => (j, j),
            PeriodeFinance.SeptJours => (j.AddDays(-6), j),
            PeriodeFinance.MoisDernier => (debutMois.AddMonths(-1), debutMois.AddDays(-1)),
            PeriodeFinance.CetteAnnee => (new DateTime(j.Year, 1, 1), j),
            _ => (debutMois, j)   // Ce mois-ci (et valeur de départ de « Personnalisée »)
        };
    }

    /// <summary>Bilan de la période (administrateur uniquement).</summary>
    public static Resultat<BilanFinancier> Bilan(DateTime du, DateTime au)
    {
        if (!Session.APermis())
            return Resultat<BilanFinancier>.Echec("Le suivi financier est réservé à l'administrateur.");
        if (au.Date < du.Date)
            return Resultat<BilanFinancier>.Echec("La date de fin est avant la date de début.");
        if ((au.Date - du.Date).TotalDays > 366 * 3)
            return Resultat<BilanFinancier>.Echec("Choisissez une période de 3 ans au maximum.");
        try
        {
            return Resultat<BilanFinancier>.Succes(FinancesRepository.Bilan(du, au), string.Empty);
        }
        catch (Exception ex) { return Resultat<BilanFinancier>.Depuis(ex); }
    }

    /// <summary>Journal des entrées d'argent de la période.</summary>
    public static List<MouvementCaisse> Mouvements(DateTime du, DateTime au) =>
        Session.APermis() ? FinancesRepository.Mouvements(du, au) : new List<MouvementCaisse>();

    /// <summary>
    /// Regroupe les recettes par mois quand la période est longue (plus de 62 jours),
    /// pour que le graphique reste lisible.
    /// </summary>
    public static List<(string Libelle, int Encaisse, int Ventes)> PointsDuGraphique(BilanFinancier b)
    {
        if (b.ParJour.Count <= 62)
            return b.ParJour.Select(j => (j.Jour.ToString("dd/MM"), j.Encaisse, j.Ventes)).ToList();

        var culture = new System.Globalization.CultureInfo("fr-FR");
        return b.ParJour
            .GroupBy(j => new DateTime(j.Jour.Year, j.Jour.Month, 1))
            .Select(g => (g.Key.ToString("MMM yy", culture), g.Sum(j => j.Encaisse), g.Sum(j => j.Ventes)))
            .ToList();
    }

    /// <summary>Écrit le journal dans un fichier CSV (séparateur « ; », lisible par Excel en français).</summary>
    public static Resultat ExporterCsv(string chemin, BilanFinancier b, IEnumerable<MouvementCaisse> mouvements)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Suivi financier du {b.Du:dd/MM/yyyy} au {b.Au:dd/MM/yyyy}");
            sb.AppendLine($"Recettes;{b.Recettes}");
            sb.AppendLine($"Encaissé sur commandes;{b.Encaisse}");
            sb.AppendLine($"Ventes de vêtements;{b.VentesVetements}");
            sb.AppendLine($"Facturé (commandes déposées);{b.Facture}");
            sb.AppendLine($"Reste à recevoir;{b.ResteARecevoir}");
            sb.AppendLine();
            sb.AppendLine("Date;Ticket;Client;Nature;Mode;Montant (FCFA);Employé");
            foreach (MouvementCaisse m in mouvements)
                sb.AppendLine(string.Join(";", m.Date.ToString("dd/MM/yyyy HH:mm"), m.NumeroTicket, Csv(m.Client),
                                          m.Nature, m.Mode, m.Montant, Csv(m.Employe)));

            // UTF-8 avec BOM : Excel affiche correctement les accents
            File.WriteAllText(chemin, sb.ToString(), new UTF8Encoding(true));
            return Resultat.Succes($"Fichier enregistré : {chemin}");
        }
        catch (Exception ex)
        {
            return Resultat.Echec($"Impossible d'écrire le fichier : {ex.Message}");
        }
    }

    // Entoure de guillemets un texte qui contient « ; » ou des guillemets
    private static string Csv(string texte) =>
        texte.Contains(';') || texte.Contains('"') ? "\"" + texte.Replace("\"", "\"\"") + "\"" : texte;
}
