// =====================================================================
//  NouveauDepotPage.xaml.cs  —  Saisie d'un dépôt   (partie Membre 3)
// ---------------------------------------------------------------------
//  Le caissier choisit le client, puis ajoute les vêtements un par un en
//  choisissant le SERVICE de chacun (les prix affichés sont ceux de ce
//  service). Les totaux, la date prévue et le circuit se mettent à jour
//  à chaque ajout. « Enregistrer » appelle DepotService.Enregistrer puis
//  ouvre le ticket.
// =====================================================================

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Fenetres;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class NouveauDepotPage : UserControl
{
    private readonly ObservableCollection<LigneCommande> _lignes = new();
    private List<Service> _services = new();
    private Client? _client;
    private int _fraisDefaut;
    private bool _pret;   // faux pendant InitializeComponent (les contrôles n'existent pas encore tous)

    public NouveauDepotPage()
    {
        InitializeComponent();
        _pret = true;
        grilleLignes.ItemsSource = _lignes;
        cmbModeAvance.ItemsSource = Enum.GetValues<ModePaiement>().Select(m => Libelles.De(m)).ToList();
        cmbModeAvance.SelectedIndex = 0;
        lblDateDepot.Text = DateTime.Today.ToString("dd/MM/yyyy");
        Loaded += (_, _) => Charger();
    }

    private void Charger()
    {
        try
        {
            _services = DepotService.Services();
            cmbService.ItemsSource = _services;
            cmbService.SelectedIndex = _services.Count > 0 ? 0 : -1;
            _fraisDefaut = DepotService.FraisLivraisonParDefaut();
            txtFrais.Text = _fraisDefaut.ToString();
            MettreAJour();
            txtRechercheClient.Focus();
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    // =========================== 1. Client ===========================

    private void RechercheClient_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            RechercherClient_Click(sender, e);
    }

    private void RechercherClient_Click(object sender, RoutedEventArgs e)
    {
        string texte = txtRechercheClient.Text.Trim();
        if (texte.Length == 0)
            return;

        List<Client> trouves = ClientService.Rechercher(texte);
        if (trouves.Count == 0)
        {
            if (Ui.Confirmer("Aucun client trouvé. Créer un nouveau client ?"))
                NouveauClient_Click(sender, e);
            return;
        }
        if (trouves.Count == 1)
        {
            ChoisirClient(trouves[0]);
            return;
        }
        listeClients.ItemsSource = trouves;          // plusieurs résultats : on laisse choisir
        listeClients.Visibility = Visibility.Visible;
    }

    private void ListeClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (listeClients.SelectedItem is Client c)
            ChoisirClient(c);
    }

    private void NouveauClient_Click(object sender, RoutedEventArgs e)
    {
        string saisie = txtRechercheClient.Text.Trim();
        bool estTelephone = saisie.Length > 0 && saisie.All(ch => char.IsDigit(ch) || ch == ' ' || ch == '+');
        var fenetre = new ClientWindow(null, estTelephone ? saisie : null) { Owner = Window.GetWindow(this) };
        if (fenetre.ShowDialog() == true)
            ChoisirClient(fenetre.Client);
    }

    private void ChoisirClient(Client c)
    {
        _client = c;
        listeClients.Visibility = Visibility.Collapsed;
        carteClient.Visibility = Visibility.Visible;
        lblClientNom.Text = c.NomComplet;
        lblClientInfos.Text = $"{c.Telephone} · {c.Email}" + (string.IsNullOrWhiteSpace(c.Adresse) ? " · pas d'adresse" : $" · {c.Adresse}");
        txtAdresse.Text = c.Adresse ?? string.Empty;
    }

    // =========================== 2. Vêtements ===========================

    private void Service_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (cmbService.SelectedItem is Service s)
        {
            cmbVetement.ItemsSource = DepotService.TarifsDuService(s.IdService);
            cmbVetement.SelectedIndex = -1;
        }
    }

    private void AjouterLigne_Click(object sender, RoutedEventArgs e)
    {
        if (cmbVetement.SelectedItem is not Tarif tarif)
        {
            Ui.Erreur("Choisissez un service puis un vêtement.");
            return;
        }
        if (!int.TryParse(txtQuantite.Text.Trim(), out int quantite) || quantite <= 0)
        {
            Ui.Erreur("La quantité doit être un nombre supérieur à 0.");
            return;
        }

        _lignes.Add(DepotService.CreerLigne(tarif, quantite, txtObservation.Text));
        txtQuantite.Text = "1";
        txtObservation.Clear();
        cmbVetement.SelectedIndex = -1;
        cmbVetement.Focus();
        MettreAJour();
    }

    private void SupprimerLigne_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: LigneCommande ligne })
        {
            _lignes.Remove(ligne);
            MettreAJour();
        }
    }

    // =========================== 3 et 4. Récupération et paiement ===========================

    private ModeRecuperation Mode => rbLivraison.IsChecked == true ? ModeRecuperation.Livraison : ModeRecuperation.Retrait;

    private void Mode_Changed(object sender, RoutedEventArgs e)
    {
        if (!_pret)
            return;   // pendant la construction de la page
        panLivraison.Visibility = Mode == ModeRecuperation.Livraison ? Visibility.Visible : Visibility.Collapsed;
        MettreAJour();
    }

    private void Montants_Changed(object sender, TextChangedEventArgs e) => MettreAJour();

    private void ToutPayer_Click(object sender, RoutedEventArgs e) =>
        txtAvance.Text = DepotService.TotalEstime(_lignes, Mode, Ui.LireMontant(txtFrais.Text) ?? 0).ToString();

    /// <summary>Recalcule et affiche totaux, date prévue, circuit et reste à payer.</summary>
    private void MettreAJour()
    {
        if (!_pret)
            return;   // pendant la construction de la page

        int frais = Mode == ModeRecuperation.Livraison ? (Ui.LireMontant(txtFrais.Text) ?? 0) : 0;
        int vetements = _lignes.Sum(l => l.SousTotal);
        int total = vetements + frais;
        int avance = Ui.LireMontant(txtAvance.Text) ?? 0;

        lblNbArticles.Text = $"Vêtements · {_lignes.Sum(l => l.Quantite)} article(s)";
        lblSousTotal.Text = Libelles.Fcfa(vetements);
        lblFrais.Text = Libelles.Fcfa(frais);
        lblTotal.Text = Libelles.Fcfa(total);
        lblReste.Text = Libelles.Fcfa(Math.Max(0, total - avance));
        lblResteLibelle.Text = Mode == ModeRecuperation.Livraison ? "Reste à payer au livreur" : "Reste à payer au retrait";

        lblDatePrevue.Text = _lignes.Count == 0 ? "—" : DepotService.DatePrevue(_lignes, _services).ToString("dd/MM/yyyy");
        bool express = _lignes.Any(l => _services.FirstOrDefault(s => s.IdService == l.IdService)?.Prioritaire == true);
        lblCircuit.Text = _lignes.Count == 0
            ? "Ajoutez les vêtements : la date prévue suit le service le plus long."
            : (DepotService.ToutEnRepassageSeul(_lignes, _services)
                  ? "Circuit : directement au repasseur (tout en repassage seul)."
                  : "Circuit : laveur puis repasseur.")
              + (express ? " Commande EXPRESS : en tête des files." : string.Empty);
    }

    private void Vider_Click(object sender, RoutedEventArgs e)
    {
        _lignes.Clear();
        _client = null;
        carteClient.Visibility = Visibility.Collapsed;
        txtRechercheClient.Clear();
        txtAvance.Text = "0";
        rbRetrait.IsChecked = true;
        txtFrais.Text = _fraisDefaut.ToString();
        MettreAJour();
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        int? avance = Ui.LireMontant(txtAvance.Text);
        int? frais = Ui.LireMontant(txtFrais.Text);
        if (avance is null || (Mode == ModeRecuperation.Livraison && frais is null))
        {
            Ui.Erreur("Les montants doivent être des nombres entiers (FCFA).");
            return;
        }

        btnEnregistrer.IsEnabled = false;
        var r = DepotService.Enregistrer(_client, _lignes.ToList(), Mode, txtAdresse.Text, frais,
                                         avance.Value, (ModePaiement)cmbModeAvance.SelectedIndex);
        btnEnregistrer.IsEnabled = true;

        if (!r.Ok || r.Valeur is null)
        {
            Ui.Erreur(r.Message);
            return;
        }

        Ui.Info(r.Message);
        new TicketWindow(r.Valeur) { Owner = Window.GetWindow(this) }.ShowDialog();
        Vider_Click(sender, e);
    }
}
