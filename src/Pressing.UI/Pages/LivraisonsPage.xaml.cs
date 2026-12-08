// =====================================================================
//  LivraisonsPage.xaml.cs  —  Travail du livreur   (partie Membre 4)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class LivraisonsPage : UserControl
{
    private Commande? _choix;

    public LivraisonsPage()
    {
        InitializeComponent();
        cmbMode.ItemsSource = Enum.GetValues<ModePaiement>().Select(m => Libelles.De(m)).ToList();
        cmbMode.SelectedIndex = 0;
        Loaded += (_, _) => Charger();
    }

    private void Charger()
    {
        try
        {
            var file = LivraisonService.File();
            var enRoute = file.Where(c => c.Statut == StatutCommande.EnLivraison).ToList();
            var pretes = file.Where(c => c.Statut is StatutCommande.Prete or StatutCommande.Avertie).ToList();
            var aVenir = file.Except(enRoute).Except(pretes).ToList();

            lblEnRoute.Text = $"En route ({enRoute.Count})";
            lblPretes.Text = $"Prêtes à livrer ({pretes.Count})";
            lblAVenir.Text = $"À venir, encore à l'atelier ({aVenir.Count})";
            listeEnRoute.ItemsSource = enRoute;
            listePretes.ItemsSource = pretes;
            listeAVenir.ItemsSource = aVenir;

            var notifs = AdminService.Notifications(RoleUtilisateur.Livreur);
            bandeau.Visibility = notifs.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            lblBandeau.Text = string.Join("   ·   ", notifs.Take(5).Select(n => $"{Libelles.De(n.Type)} : {n.NumeroTicket}"));

            // On garde la commande choisie si elle est toujours dans la file
            Afficher(_choix is null ? null : file.FirstOrDefault(c => c.IdCommande == _choix.IdCommande));
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    private void Choisir_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Commande c })
            Afficher(c);
    }

    /// <summary>Remplit le panneau de droite selon l'état de la commande choisie.</summary>
    private void Afficher(Commande? c)
    {
        _choix = c;
        lblAucune.Visibility = c is null ? Visibility.Visible : Visibility.Collapsed;
        panAction.Visibility = c is null ? Visibility.Collapsed : Visibility.Visible;
        if (c is null)
        {
            Tiroir.Fermer(tiroir);
            return;
        }
        Tiroir.Ouvrir(tiroir);

        lblChoix.Text = $"{c.NomClient} · {c.NumeroTicket}";
        lblChoixInfos.Text = $"{c.AdresseLivraison}\nTél. {c.TelephoneClient} · {c.Services}";

        panMontants.Children.Clear();
        Ligne($"Total (dont livraison {Libelles.Fcfa(c.FraisLivraison ?? 0)})", Libelles.Fcfa(c.MontantTotal));
        Ligne("Déjà payé", Libelles.Fcfa(c.MontantPaye));
        Ligne("Reste à payer", Libelles.Fcfa(c.ResteAPayer));

        btnPartir.Visibility = c.Statut is StatutCommande.Prete or StatutCommande.Avertie ? Visibility.Visible : Visibility.Collapsed;
        panRemise.Visibility = c.Statut == StatutCommande.EnLivraison ? Visibility.Visible : Visibility.Collapsed;
        lblAttente.Visibility = btnPartir.Visibility == Visibility.Collapsed && panRemise.Visibility == Visibility.Collapsed
            ? Visibility.Visible : Visibility.Collapsed;
        txtMontant.Text = c.ResteAPayer.ToString();
    }

    private void Ligne(string libelle, string montant)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.Children.Add(new TextBlock { Text = libelle, Margin = new Thickness(0, 0, 90, 0), TextWrapping = TextWrapping.Wrap });
        g.Children.Add(new TextBlock { Text = montant, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right });
        panMontants.Children.Add(g);
    }

    private void FermerTiroir_Click(object sender, RoutedEventArgs e) => Afficher(null);

    private void Partir_Click(object sender, RoutedEventArgs e)
    {
        if (_choix is null) return;
        Ui.Afficher(LivraisonService.Partir(_choix));
        Charger();
    }

    private void Livrer_Click(object sender, RoutedEventArgs e)
    {
        if (_choix is null) return;
        int? montant = Ui.LireMontant(txtMontant.Text);
        if (montant is null)
        {
            Ui.Erreur("Saisissez un montant en chiffres.");
            return;
        }
        if (Ui.Afficher(LivraisonService.Livrer(_choix, montant.Value, (ModePaiement)cmbMode.SelectedIndex)))
            _choix = null;
        Charger();
    }

    private void Echec_Click(object sender, RoutedEventArgs e)
    {
        if (_choix is null) return;
        if (!Ui.Confirmer("Le client était absent ? La commande reviendra « Prête » au pressing.")) return;
        Ui.Afficher(LivraisonService.Echec(_choix));
        Charger();
    }

    private void Vues_Click(object sender, RoutedEventArgs e)
    {
        foreach (var n in AdminService.Notifications(RoleUtilisateur.Livreur))
            AdminService.MarquerTraitee(n.IdNotification);
        Charger();
        (Window.GetWindow(this) as Fenetres.FenetrePrincipale)?.RafraichirCloche();
    }
}
