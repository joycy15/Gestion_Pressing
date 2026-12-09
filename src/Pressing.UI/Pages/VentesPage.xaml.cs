// =====================================================================
//  VentesPage.xaml.cs  —  Vente des vêtements non retirés   (partie Membre 5)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class VentesPage : UserControl
{
    /// <summary>Ligne de la grille : la commande + la date de vente possible.</summary>
    public sealed class LigneVente
    {
        public required Commande Commande { get; init; }
        public DateTime? Le { get; init; }
        public bool Vendable => Le is not null && DateTime.Today >= Le.Value;
        public string Possible => Le is null ? "—" : Vendable ? "Oui, dès maintenant" : $"le {Le:dd/MM/yyyy}";
    }

    private LigneVente? _choix;

    public VentesPage()
    {
        InitializeComponent();
        Loaded += (_, _) => Charger();
    }

    private void Charger()
    {
        try
        {
            var lignes = RetraitVenteService.Averties()
                .Select(c => new LigneVente { Commande = c, Le = RetraitVenteService.VentePossibleLe(c) })
                .OrderByDescending(l => l.Vendable).ThenBy(l => l.Le)
                .ToList();
            grille.ItemsSource = lignes;
            lblTitre.Text = $"Commandes averties ({lignes.Count}) · vendables : {lignes.Count(l => l.Vendable)}";
            lblRegle.Text = "Une commande prête et non retirée est avertie par email après le délai d'avertissement. " +
                            "Elle peut être vendue une fois le délai de grâce passé (délais dans Paramètres).";
            Afficher(null);
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    private void Grille_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        Afficher(grille.SelectedItem as LigneVente);

    private void Afficher(LigneVente? l)
    {
        _choix = l;
        lblAucune.Visibility = l is null ? Visibility.Visible : Visibility.Collapsed;
        panVente.Visibility = l is null ? Visibility.Collapsed : Visibility.Visible;
        if (l is null)
        {
            Tiroir.Fermer(tiroir);
            return;
        }
        Tiroir.Ouvrir(tiroir);

        Commande? detail = AtelierService.Detail(l.Commande.IdCommande);
        lblChoix.Text = $"{l.Commande.NumeroTicket} · {l.Commande.NomClient}";
        listeLignes.ItemsSource = detail?.Lignes;
        lblTotalArticles.Text = Libelles.Fcfa(l.Commande.MontantTotal);
        lblDejaPaye.Text = Libelles.Fcfa(l.Commande.MontantPaye);
        lblResteDu.Text = Libelles.Fcfa(l.Commande.ResteAPayer);
        lblEtat.Text = l.Vendable
            ? "Délai de grâce dépassé : la vente est permise."
            : $"Délai de grâce en cours : vente possible {l.Possible}.";
        lblEtat.Foreground = l.Vendable ? Couleurs.Brosse("#087A5B") : Couleurs.Brosse("#C2412F");
        btnVendre.IsEnabled = l.Vendable;
        txtPrix.Text = string.Empty;
    }

    private void FermerTiroir_Click(object sender, RoutedEventArgs e)
    {
        grille.SelectedItem = null;
        Tiroir.Fermer(tiroir);
    }

    private void Vendre_Click(object sender, RoutedEventArgs e)
    {
        if (_choix is null) return;
        int? prix = Ui.LireMontant(txtPrix.Text);
        if (prix is null)
        {
            Ui.Erreur("Saisissez le prix de vente en chiffres.");
            return;
        }
        if (!Ui.Confirmer($"Enregistrer la vente de {_choix.Commande.NumeroTicket} pour {Libelles.Fcfa(prix.Value)} ? C'est définitif."))
            return;
        Ui.Afficher(RetraitVenteService.Vendre(_choix.Commande, prix.Value));
        Charger();
    }
}
