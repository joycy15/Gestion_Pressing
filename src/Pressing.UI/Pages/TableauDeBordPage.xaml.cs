// =====================================================================
//  TableauDeBordPage.xaml.cs  —  Chiffres du jour   (partie Membre 2)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Fenetres;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class TableauDeBordPage : UserControl
{
    private readonly FenetrePrincipale _fenetre;

    public TableauDeBordPage(FenetrePrincipale fenetre)
    {
        InitializeComponent();
        _fenetre = fenetre;
        Loaded += (_, _) => Charger();
    }

    private void Charger()
    {
        try
        {
            var n = AdminService.CommandesParStatut();
            lblDeposees.Text = n[StatutCommande.Deposee].ToString();
            lblAtelier.Text = (n[StatutCommande.EnLavage] + n[StatutCommande.EnRepassage]).ToString();
            lblAtelierDetail.Text = $"{n[StatutCommande.EnLavage]} en lavage · {n[StatutCommande.EnRepassage]} en repassage";
            lblPretes.Text = n[StatutCommande.Prete].ToString();
            lblLivraison.Text = n[StatutCommande.EnLivraison].ToString();
            lblAverties.Text = n[StatutCommande.Avertie].ToString();

            AfficherGraphique(n);

            var encaisse = AdminService.EncaisseDuJour();
            lblJour.Text = $"Encaissé aujourd'hui · {DateTime.Today:dd/MM/yyyy}";
            lblEncaisse.Text = Libelles.Fcfa(encaisse.Values.Sum());
            panModes.Children.Clear();
            foreach (var (mode, montant) in encaisse)
            {
                var ligne = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                ligne.Children.Add(new TextBlock { Text = Libelles.De(mode), Foreground = System.Windows.Media.Brushes.White });
                ligne.Children.Add(new TextBlock
                {
                    Text = Libelles.Fcfa(montant), Foreground = System.Windows.Media.Brushes.White,
                    FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right
                });
                panModes.Children.Add(ligne);
            }

            if (Session.APermis())
            {
                var alertes = AdminService.Notifications(RoleUtilisateur.Administrateur);
                listeAlertes.ItemsSource = alertes;
                lblAucuneAlerte.Visibility = alertes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                carteAlertes.Visibility = Visibility.Collapsed;   // le caissier n'a pas d'alertes
            }
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    // ------------------------- Graphique en barres -------------------------

    private const double HauteurBarre = 230;   // hauteur de la barre la plus haute

    /// <summary>Administrateur : recettes des 7 derniers jours. Autres rôles : commandes par statut.</summary>
    private void AfficherGraphique(Dictionary<StatutCommande, int> parStatut)
    {
        if (Session.APermis())
        {
            Resultat<BilanFinancier> r = FinanceService.Bilan(DateTime.Today.AddDays(-6), DateTime.Today);
            if (r.Ok && r.Valeur is not null)
            {
                var culture = new System.Globalization.CultureInfo("fr-FR");
                var points = new List<(string Libelle, int Valeur)>();
                for (int i = 6; i >= 0; i--)
                {
                    DateTime jour = DateTime.Today.AddDays(-i);
                    int total = r.Valeur.ParJour.Where(j => j.Jour.Date == jour).Sum(j => j.Total);
                    points.Add((jour.ToString("ddd dd", culture), total));
                }
                lblTitreGraphique.Text = "Recettes des 7 derniers jours";
                lblSousTitreGraphique.Text = $"Total : {Libelles.Fcfa(points.Sum(p => p.Valeur))} (paiements + ventes de vêtements)";
                Dessiner(points, (Brush)FindResource("Menthe"), fcfa: true);
                return;
            }
        }

        lblTitreGraphique.Text = "Commandes par statut";
        lblSousTitreGraphique.Text = "Situation actuelle du pressing";
        var statuts = new[] { StatutCommande.Deposee, StatutCommande.EnLavage, StatutCommande.EnRepassage,
                              StatutCommande.Prete, StatutCommande.EnLivraison, StatutCommande.Avertie };
        Dessiner(statuts.Select(s => (Libelles.De(s), parStatut[s])).ToList(), (Brush)FindResource("Menthe"), fcfa: false);
    }

    /// <summary>Dessine une barre par point, avec sa valeur au-dessus et son libellé en dessous.</summary>
    private void Dessiner(List<(string Libelle, int Valeur)> points, Brush couleur, bool fcfa)
    {
        zoneGraphique.Children.Clear();
        zoneGraphique.ColumnDefinitions.Clear();
        int max = Math.Max(1, points.Max(p => p.Valeur));

        for (int i = 0; i < points.Count; i++)
        {
            zoneGraphique.ColumnDefinitions.Add(new ColumnDefinition());
            var (libelle, valeur) = points[i];

            var colonne = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 6, 0) };
            colonne.Children.Add(new TextBlock
            {
                Text = valeur == 0 ? "–" : fcfa ? Libelles.Fcfa(valeur).Replace(" FCFA", "") : valeur.ToString(),
                FontSize = 12, FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4)
            });
            colonne.Children.Add(new Border
            {
                Background = couleur, CornerRadius = new CornerRadius(6, 6, 0, 0),
                Height = Math.Max(valeur == 0 ? 2 : 6, HauteurBarre * valeur / max), MaxWidth = 64
            });
            colonne.Children.Add(new Border { Height = 1, Background = (Brush)FindResource("Ligne") });
            colonne.Children.Add(new TextBlock
            {
                Text = libelle, FontSize = 11.5, Foreground = (Brush)FindResource("TexteDoux"),
                HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0)
            });

            Grid.SetColumn(colonne, i);
            zoneGraphique.Children.Add(colonne);
        }
    }

    private void Commandes_Click(object sender, RoutedEventArgs e) => _fenetre.Ouvrir("Commandes");
    private void Depot_Click(object sender, RoutedEventArgs e) => _fenetre.Ouvrir("Nouveau dépôt");
    private void Retrait_Click(object sender, RoutedEventArgs e) => _fenetre.Ouvrir("Retrait");
}
