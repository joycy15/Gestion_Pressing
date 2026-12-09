// =====================================================================
//  ClientsPage.xaml.cs  —  Gestion des clients   (partie Membre 3)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Fenetres;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class ClientsPage : UserControl
{
    private Client? _client;

    public ClientsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => Charger();
    }

    private void Charger(int? idASelectionner = null)
    {
        try
        {
            var liste = ClientService.Rechercher(txtRecherche.Text);
            grille.ItemsSource = liste;
            lblCompte.Text = $"{liste.Count} client(s)";
            int? id = idASelectionner ?? _client?.IdClient;
            if (id is not null)
                grille.SelectedItem = liste.FirstOrDefault(c => c.IdClient == id);
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    private void FermerTiroir_Click(object sender, RoutedEventArgs e)
    {
        grille.SelectedItem = null;
        Tiroir.Fermer(tiroir);
    }

    private void Rechercher_Click(object sender, RoutedEventArgs e) => Charger();

    private void Recherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Charger();
    }

    private void Grille_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (grille.SelectedItem is Client c)
            AfficherFiche(c);
    }

    private void AfficherFiche(Client c)
    {
        _client = c;
        lblAucun.Visibility = Visibility.Collapsed;
        zoneFiche.Visibility = Visibility.Visible;
        Tiroir.Ouvrir(tiroir);
        lblNom.Text = c.NomComplet;
        lblContact.Text = $"{c.Telephone} · {c.Email}";
        lblAdresse.Text = string.IsNullOrWhiteSpace(c.Adresse) ? "Pas d'adresse (nécessaire pour la livraison)" : c.Adresse;

        var historique = ClientService.Historique(c.IdClient);
        grilleHistorique.ItemsSource = historique;
        lblNbCommandes.Text = historique.Count.ToString();
        lblResteDu.Text = Libelles.Fcfa(ClientService.ResteDu(c.IdClient));
    }

    private void Nouveau_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new ClientWindow { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() == true)
            Charger(fenetre.Client.IdClient);
    }

    private void Modifier_Click(object sender, RoutedEventArgs e)
    {
        if (_client is null) return;
        var fenetre = new ClientWindow(_client) { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() == true)
            Charger(fenetre.Client.IdClient);
    }
}
