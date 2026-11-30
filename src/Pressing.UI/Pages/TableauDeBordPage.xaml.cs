// =====================================================================
//  TableauDeBordPage.xaml.cs  —  Chiffres du jour   (partie Membre 2)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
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

            grille.ItemsSource = AtelierService.Rechercher(null, null).Take(10).ToList();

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

    private void Commandes_Click(object sender, RoutedEventArgs e) => _fenetre.Ouvrir("Commandes");
    private void Depot_Click(object sender, RoutedEventArgs e) => _fenetre.Ouvrir("Nouveau dépôt");
    private void Retrait_Click(object sender, RoutedEventArgs e) => _fenetre.Ouvrir("Retrait");
}
