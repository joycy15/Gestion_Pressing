// =====================================================================
//  FinancesPage.xaml.cs  —  Suivi financier   (administrateur)
// ---------------------------------------------------------------------
//  Tous les calculs sont faits par la base (FinancesRepository) ; cette
//  page ne fait que les afficher : chiffres clés, graphique, barres de
//  répartition et journal. Le bouton Exporter écrit un fichier CSV.
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class FinancesPage : UserControl
{
    /// <summary>Une barre du graphique.</summary>
    public sealed class Barre
    {
        public string Libelle { get; init; } = string.Empty;
        public string Info { get; init; } = string.Empty;
        public double HauteurEncaisse { get; init; }
        public double HauteurVentes { get; init; }
    }

    /// <summary>Une ligne de répartition (service, mode, moment).</summary>
    public sealed class Repartition
    {
        public string Libelle { get; init; } = string.Empty;
        public string Detail { get; init; } = string.Empty;
        public string Montant { get; init; } = string.Empty;
        public double Pourcentage { get; init; }
        public Brush Couleur { get; init; } = Brushes.Gray;
    }

    private const double HauteurGraphique = 200;   // hauteur max d'une barre (le libellé est en dessous)

    private BilanFinancier? _bilan;
    private List<MouvementCaisse> _mouvements = new();
    private bool _pret;              // évite les rechargements pendant l'initialisation
    private bool _changementAuto;    // vrai quand le code change lui-même les dates

    public FinancesPage()
    {
        InitializeComponent();
        cmbPeriode.ItemsSource = Enum.GetValues<PeriodeFinance>().Select(p => FinanceService.Libelle(p)).ToList();
        cmbPeriode.SelectedIndex = (int)PeriodeFinance.CeMois;
        AppliquerPeriode(PeriodeFinance.CeMois);
        _pret = true;
        Loaded += (_, _) => Charger();
    }

    // --------------------------- Période ---------------------------

    private void AppliquerPeriode(PeriodeFinance p)
    {
        var (du, au) = FinanceService.Dates(p);
        _changementAuto = true;
        dpDu.SelectedDate = du;
        dpAu.SelectedDate = au;
        _changementAuto = false;
    }

    private void Periode_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_pret) return;
        var p = (PeriodeFinance)cmbPeriode.SelectedIndex;
        if (p == PeriodeFinance.Personnalisee) return;   // l'utilisateur choisit les dates lui-même
        AppliquerPeriode(p);
        Charger();
    }

    private void Date_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_pret || _changementAuto) return;
        // Une date choisie à la main = période personnalisée
        _pret = false;
        cmbPeriode.SelectedIndex = (int)PeriodeFinance.Personnalisee;
        _pret = true;
        Charger();
    }

    private void Actualiser_Click(object sender, RoutedEventArgs e) => Charger();

    // --------------------------- Chargement ---------------------------

    private void Charger()
    {
        DateTime du = dpDu.SelectedDate ?? DateTime.Today;
        DateTime au = dpAu.SelectedDate ?? DateTime.Today;

        var r = FinanceService.Bilan(du, au);
        if (!r.Ok || r.Valeur is null)
        {
            Ui.Erreur(r.Message);
            return;
        }
        _bilan = r.Valeur;
        _mouvements = FinanceService.Mouvements(du, au);

        AfficherChiffres(_bilan);
        AfficherGraphique(_bilan);
        AfficherRepartitions(_bilan);

        grilleJournal.ItemsSource = _mouvements;
        lblJournal.Text = $"{_mouvements.Count} entrée(s) · total {Libelles.Fcfa(_mouvements.Sum(m => m.Montant))}";
    }

    private void AfficherChiffres(BilanFinancier b)
    {
        lblRecettes.Text = Libelles.Fcfa(b.Recettes);
        lblEncaisse.Text = Libelles.Fcfa(b.Encaisse);
        lblEncaisseDetail.Text = $"{b.NbPaiements} paiement(s)";
        lblVentes.Text = Libelles.Fcfa(b.VentesVetements);
        lblVentesDetail.Text = $"{b.NbVentes} commande(s) vendue(s)";
        lblFacture.Text = Libelles.Fcfa(b.Facture);
        lblFactureDetail.Text = $"{b.NbCommandes} commande(s) · dont livraison {Libelles.Fcfa(b.FraisLivraison)}";
        lblReste.Text = Libelles.Fcfa(b.ResteARecevoir);
    }

    private void AfficherGraphique(BilanFinancier b)
    {
        var points = FinanceService.PointsDuGraphique(b);
        int max = Math.Max(1, points.Count == 0 ? 1 : points.Max(p => p.Encaisse + p.Ventes));
        bool parMois = b.ParJour.Count > 62;
        lblGraphique.Text = parMois ? "Recettes par mois" : "Recettes par jour";
        lblMax.Text = $"Plus haut : {Libelles.Fcfa(max)}";

        // Sur une longue suite de jours, on n'affiche qu'un libellé sur quelques-uns
        int pas = points.Count <= 16 ? 1 : (int)Math.Ceiling(points.Count / 16.0);
        graphique.ItemsSource = points.Select((p, i) => new Barre
        {
            Libelle = i % pas == 0 ? p.Libelle : string.Empty,
            Info = $"{p.Libelle} : {Libelles.Fcfa(p.Encaisse + p.Ventes)}  (encaissé {Libelles.Fcfa(p.Encaisse)}, ventes {Libelles.Fcfa(p.Ventes)})",
            HauteurEncaisse = HauteurGraphique * p.Encaisse / max,
            HauteurVentes = HauteurGraphique * p.Ventes / max
        }).ToList();
    }

    private void AfficherRepartitions(BilanFinancier b)
    {
        Brush menthe = Couleurs.Brosse("#087A5B");
        Brush safran = Couleurs.Brosse("#F4B23E");
        Brush petrole = Couleurs.Brosse("#12332F");

        int totalServices = Math.Max(1, b.ParService.Sum(s => s.Montant));
        listeServices.ItemsSource = b.ParService.Select(s => new Repartition
        {
            Libelle = s.Libelle,
            Detail = $"· {s.Quantite} vêtement(s)",
            Montant = Libelles.Fcfa(s.Montant),
            Pourcentage = 100.0 * s.Montant / totalServices,
            Couleur = petrole
        }).ToList();
        lblAucunService.Visibility = b.ParService.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        int totalEncaisse = Math.Max(1, b.Encaisse);
        listeModes.ItemsSource = b.ParMode.Select(m => new Repartition
        {
            Libelle = Libelles.De(m.Key),
            Detail = $"· {Math.Round(100.0 * m.Value / totalEncaisse)} %",
            Montant = Libelles.Fcfa(m.Value),
            Pourcentage = 100.0 * m.Value / totalEncaisse,
            Couleur = menthe
        }).ToList();

        listeMoments.ItemsSource = b.ParMoment.Select(m => new Repartition
        {
            Libelle = m.Key switch
            {
                MomentPaiement.Depot => "Avances au dépôt",
                MomentPaiement.Retrait => "Au retrait",
                _ => "Au livreur"
            },
            Detail = $"· {Math.Round(100.0 * m.Value / totalEncaisse)} %",
            Montant = Libelles.Fcfa(m.Value),
            Pourcentage = 100.0 * m.Value / totalEncaisse,
            Couleur = safran
        }).ToList();
    }

    // --------------------------- Export ---------------------------

    private void Exporter_Click(object sender, RoutedEventArgs e)
    {
        if (_bilan is null) return;
        var dialogue = new SaveFileDialog
        {
            Title = "Exporter le suivi financier",
            Filter = "Fichier CSV (Excel)|*.csv",
            FileName = $"Finances_{_bilan.Du:yyyy-MM-dd}_au_{_bilan.Au:yyyy-MM-dd}.csv"
        };
        if (dialogue.ShowDialog(Window.GetWindow(this)) == true)
            Ui.Afficher(FinanceService.ExporterCsv(dialogue.FileName, _bilan, _mouvements));
    }
}
