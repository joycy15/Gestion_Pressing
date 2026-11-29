// =====================================================================
//  CommandesPage.xaml.cs  —  Liste et détail des commandes   (partie Membre 4)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Fenetres;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class CommandesPage : UserControl
{
    private Commande? _selection;
    private bool _pret;

    public CommandesPage()
    {
        InitializeComponent();
        // Filtre : « Tous les statuts » puis chaque statut en français
        var filtres = new List<string> { "Tous les statuts" };
        filtres.AddRange(Enum.GetValues<StatutCommande>().Select(s => Libelles.De(s)));
        cmbStatut.ItemsSource = filtres;
        cmbStatut.SelectedIndex = 0;
        _pret = true;
        Loaded += (_, _) => Charger();
    }

    /// <summary>Statut choisi dans le filtre (null = tous).</summary>
    private StatutCommande? StatutFiltre =>
        cmbStatut.SelectedIndex <= 0 ? null : (StatutCommande)(cmbStatut.SelectedIndex - 1);

    private void Charger()
    {
        try
        {
            int? idAvant = _selection?.IdCommande;
            var liste = AtelierService.Rechercher(txtRecherche.Text, StatutFiltre);
            grille.ItemsSource = liste;
            lblCompte.Text = $"{liste.Count} commande(s) affichée(s) · 200 au maximum, les plus récentes d'abord";
            if (idAvant is int id)
                grille.SelectedItem = liste.FirstOrDefault(c => c.IdCommande == id);
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    private void Rechercher_Click(object sender, RoutedEventArgs e) => Charger();

    private void Recherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Charger();
    }

    private void Filtre_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_pret) Charger();
    }

    private void Grille_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (grille.SelectedItem is Commande c)
            AfficherDetail(c.IdCommande);
    }

    /// <summary>Charge la commande complète et remplit le panneau de droite.</summary>
    private void AfficherDetail(int idCommande)
    {
        Commande? c = AtelierService.Detail(idCommande);
        _selection = c;
        if (c is null)
            return;

        lblAucune.Visibility = Visibility.Collapsed;
        zoneDetail.Visibility = Visibility.Visible;

        lblTicket.Text = c.NumeroTicket;
        pastille.Content = c;
        lblClient.Text = c.NomClient;
        lblInfos.Text = $"{c.TelephoneClient} · {c.Services}" + (c.Prioritaire ? " · EXPRESS" : string.Empty);
        lblRecuperation.Text = c.EstALivrer ? $"Livraison : {c.AdresseLivraison}" : "Retrait au pressing";
        lblDates.Text = $"Déposée le {c.DateDepot:dd/MM/yyyy HH:mm} · prête prévue le {c.DateRetraitPrevue:dd/MM/yyyy}";

        listeLignes.ItemsSource = c.Lignes;

        panMontants.Children.Clear();
        if (c.EstALivrer)
            AjouterMontant("Frais de livraison", Libelles.Fcfa(c.FraisLivraison ?? 0));
        AjouterMontant("Total", Libelles.Fcfa(c.MontantTotal), gras: true);
        foreach (Paiement p in c.Paiements)
            AjouterMontant($"{Libelles.De(p.Moment)} · {Libelles.De(p.ModePaiement)} · {p.DatePaiement:dd/MM}", "− " + Libelles.Fcfa(p.Montant));
        AjouterMontant("Reste à payer", Libelles.Fcfa(c.ResteAPayer), gras: true);

        listeHistorique.ItemsSource = AtelierService.Historique(c.IdCommande).Select(h => h.ToString()).ToList();

        // Boutons selon le rôle et l'état de la commande
        bool modifiable = c.Statut is not (StatutCommande.EnLivraison or StatutCommande.Livree or StatutCommande.Retiree
                                           or StatutCommande.Vendue or StatutCommande.Annulee);
        btnMode.Content = c.EstALivrer ? "Le client viendra au pressing (retrait)" : "Le client veut être livré";
        btnMode.Visibility = Session.APermis(RoleUtilisateur.Caissier) && modifiable ? Visibility.Visible : Visibility.Collapsed;
        bool annulable = c.Statut is StatutCommande.Deposee or StatutCommande.EnLavage or StatutCommande.EnRepassage
                                    or StatutCommande.Prete or StatutCommande.Avertie;
        btnAnnuler.Visibility = Session.APermis() && annulable ? Visibility.Visible : Visibility.Collapsed;
        lblAnnulation.Visibility = btnAnnuler.Visibility;
    }

    private void AjouterMontant(string libelle, string montant, bool gras = false)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.Children.Add(new TextBlock { Text = libelle, FontWeight = gras ? FontWeights.Bold : FontWeights.Normal, Margin = new Thickness(0, 0, 90, 0), TextWrapping = TextWrapping.Wrap });
        g.Children.Add(new TextBlock { Text = montant, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right });
        panMontants.Children.Add(g);
    }

    private void Ticket_Click(object sender, RoutedEventArgs e)
    {
        if (_selection is not null)
            new TicketWindow(_selection) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void Mode_Click(object sender, RoutedEventArgs e)
    {
        if (_selection is null) return;
        int id = _selection.IdCommande;
        Resultat r;
        if (_selection.EstALivrer)
        {
            r = LivraisonService.ModifierMode(_selection, ModeRecuperation.Retrait, null, null);
        }
        else
        {
            var client = ClientService.Rechercher(_selection.TelephoneClient).FirstOrDefault(x => x.IdClient == _selection.IdClient);
            if (string.IsNullOrWhiteSpace(client?.Adresse))
            {
                Ui.Erreur("Ce client n'a pas d'adresse : complétez sa fiche (page Clients) avant de choisir la livraison.");
                return;
            }
            if (!Ui.Confirmer($"Livrer à : {client.Adresse} ? Les frais de livraison seront ajoutés au total."))
                return;
            r = LivraisonService.ModifierMode(_selection, ModeRecuperation.Livraison, client.Adresse, null);
        }
        Ui.Afficher(r);
        Charger();
        AfficherDetail(id);
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        if (_selection is null) return;
        int id = _selection.IdCommande;
        if (!Ui.Confirmer($"Annuler définitivement la commande {_selection.NumeroTicket} ?")) return;
        Ui.Afficher(AtelierService.Annuler(_selection));
        Charger();
        AfficherDetail(id);
    }
}
