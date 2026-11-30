// =====================================================================
//  RetraitPage.xaml.cs  —  Retrait au comptoir   (partie Membre 5)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class RetraitPage : UserControl
{
    private Commande? _commande;
    private int _coches;

    public RetraitPage()
    {
        InitializeComponent();
        cmbMode.ItemsSource = Enum.GetValues<ModePaiement>().Select(m => Libelles.De(m)).ToList();
        cmbMode.SelectedIndex = 0;
        Loaded += (_, _) => txtRecherche.Focus();
    }

    private void Recherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Rechercher_Click(sender, e);
    }

    private void Rechercher_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var trouvees = RetraitVenteService.Chercher(txtRecherche.Text.Trim());
            if (trouvees.Count == 0)
            {
                Ui.Info("Aucune commande prête trouvée pour ce ticket ou ce téléphone.");
                return;
            }
            if (trouvees.Count == 1)
            {
                Afficher(trouvees[0].IdCommande);
                return;
            }
            listeResultats.ItemsSource = trouvees;
            listeResultats.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    private void Resultats_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (listeResultats.SelectedItem is Commande c)
            Afficher(c.IdCommande);
    }

    private void Afficher(int idCommande)
    {
        Commande? c = AtelierService.Detail(idCommande);
        _commande = c;
        listeResultats.Visibility = Visibility.Collapsed;
        zoneCommande.Visibility = c is null ? Visibility.Collapsed : Visibility.Visible;
        if (c is null) return;

        lblClient.Text = $"{c.NomClient} · {c.NumeroTicket}";
        pastille.Content = c;
        lblInfos.Text = $"{c.TelephoneClient} · déposée le {c.DateDepot:dd/MM/yyyy} · {c.Services}";
        _coches = 0;
        listeArticles.ItemsSource = c.Lignes;
        lblVerifies.Text = $"0 article(s) sur {c.Lignes.Count} vérifié(s)";
        lblLivraison.Text = c.EstALivrer
            ? "Attention : le client avait choisi la livraison. S'il vient lui-même, passez d'abord la commande en retrait (page Commandes) : les frais seront retirés."
            : string.Empty;

        panMontants.Children.Clear();
        Ligne("Total", Libelles.Fcfa(c.MontantTotal));
        foreach (Paiement p in c.Paiements)
            Ligne($"Déjà payé · {Libelles.De(p.ModePaiement)} ({Libelles.De(p.Moment).ToLowerInvariant()})", Libelles.Fcfa(p.Montant));
        Ligne("Reste à payer", Libelles.Fcfa(c.ResteAPayer), gros: true);
        txtMontant.Text = c.ResteAPayer.ToString();
        btnRetirer.IsEnabled = c.Statut is StatutCommande.Prete or StatutCommande.Avertie;
    }

    private void Ligne(string libelle, string montant, bool gros = false)
    {
        var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        g.Children.Add(new TextBlock { Text = libelle, FontWeight = gros ? FontWeights.Bold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center });
        g.Children.Add(new TextBlock { Text = montant, FontWeight = FontWeights.Bold, FontSize = gros ? 24 : 13, HorizontalAlignment = HorizontalAlignment.Right });
        panMontants.Children.Add(g);
    }

    private void Article_Coche(object sender, RoutedEventArgs e)
    {
        if (_commande is null || sender is not CheckBox cb) return;
        _coches += cb.IsChecked == true ? 1 : -1;
        lblVerifies.Text = $"{_coches} article(s) sur {_commande.Lignes.Count} vérifié(s)";
    }

    private void Retirer_Click(object sender, RoutedEventArgs e)
    {
        if (_commande is null) return;
        if (_coches < _commande.Lignes.Count && !Ui.Confirmer("Tous les articles n'ont pas été cochés. Valider quand même le retrait ?"))
            return;
        int? montant = Ui.LireMontant(txtMontant.Text);
        if (montant is null)
        {
            Ui.Erreur("Saisissez un montant en chiffres.");
            return;
        }
        if (Ui.Afficher(RetraitVenteService.Retirer(_commande, montant.Value, (ModePaiement)cmbMode.SelectedIndex)))
        {
            _commande = null;
            zoneCommande.Visibility = Visibility.Collapsed;
            txtRecherche.Clear();
            txtRecherche.Focus();
        }
    }
}
