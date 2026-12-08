// =====================================================================
//  FenetrePrincipale.xaml.cs  —  Menu par rôle et navigation
// ---------------------------------------------------------------------
//  Chaque entrée du menu = (groupe, icône, titre, sous-titre, rôles autorisés,
//  fonction qui crée la page). Seules les entrées permises au rôle connecté
//  sont affichées (l'administrateur voit tout).
//
//  Deux minuteries :
//    - toutes les minutes : nombre de notifications sur la cloche ;
//    - toutes les heures  : emails automatiques (prête, avertissements, à vendre),
//      lancés aussi une première fois à l'ouverture.
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;
using Pressing.UI.Pages;

namespace Pressing.UI.Fenetres;

public partial class FenetrePrincipale : Window
{
    /// <summary>Une entrée du menu.</summary>
    private sealed record Entree(string Groupe, string Icone, string Titre, string SousTitre,
                                 RoleUtilisateur[] Roles, Func<UserControl> Creer);

    private readonly List<Entree> _entrees;
    private readonly Dictionary<string, Button> _boutons = new();
    private readonly DispatcherTimer _minuteNotif = new() { Interval = TimeSpan.FromMinutes(1) };
    private readonly DispatcherTimer _minuteEmails = new() { Interval = TimeSpan.FromHours(1) };
    private bool _deconnexion;

    public FenetrePrincipale()
    {
        InitializeComponent();

        var caisse = new[] { RoleUtilisateur.Caissier };
        var admin = Array.Empty<RoleUtilisateur>();   // vide = administrateur seulement

        _entrees = new List<Entree>
        {
            new("COMPTOIR", "", "Tableau de bord", "Vue d'ensemble du pressing", caisse, () => new TableauDeBordPage(this)),
            new("COMPTOIR", "", "Nouveau dépôt", "Un service par vêtement · le ticket est imprimé à l'enregistrement", caisse, () => new NouveauDepotPage()),
            new("COMPTOIR", "", "Commandes", "Filtrez par statut, ouvrez le détail et l'historique", caisse, () => new CommandesPage()),
            new("COMPTOIR", "", "Retrait", "Retrouvez la commande, vérifiez les articles, encaissez le reste", caisse, () => new RetraitPage()),
            new("COMPTOIR", "", "Clients", "Fiche client, historique des commandes et reste dû", caisse, () => new ClientsPage()),
            new("COMPTOIR", "\uE8D7", "Vérifier un reçu", "Scannez le QR code : authenticité de la signature numérique", caisse, () => new VerificationRecuPage()),
            new("ATELIER", "", "Lavage", "Vos commandes à laver · express en premier", new[] { RoleUtilisateur.Laveur }, () => new AtelierPage(AtelierPage.Mode.Lavage)),
            new("ATELIER", "", "Repassage", "Commandes lavées et « repassage seul » · express en premier", new[] { RoleUtilisateur.Repasseur }, () => new AtelierPage(AtelierPage.Mode.Repassage)),
            new("LIVRAISON", "", "Livraisons", "Les commandes à livrer, dès le dépôt", new[] { RoleUtilisateur.Livreur }, () => new LivraisonsPage()),
            new("GÉRANT", "", "Notifications et emails", "Alertes et journal de tous les emails envoyés", admin, () => new NotificationsPage()),
            new("GÉRANT", "", "Ventes", "Vêtements non retirés après l'avertissement et le délai de grâce", admin, () => new VentesPage()),
            new("GÉRANT", "\uE8EF", "Finances", "Recettes, lavages, ventes de vêtements, paiements et reste à recevoir", admin, () => new FinancesPage()),
            new("GÉRANT", "", "Paramètres", "Employés, services, tarifs, délais et frais", admin, () => new ParametresPage()),
        };

        Utilisateur moi = Session.Courant;
        lblLogin.Text = moi.Login;
        lblRole.Text = Libelles.De(moi.Role);
        lblInitiales.Text = moi.Login.Length >= 2 ? moi.Login[..2].ToUpperInvariant() : moi.Login.ToUpperInvariant();

        ConstruireMenu();
        Ouvrir(_entrees.First(e => Session.APermis(e.Roles)).Titre);

        _minuteNotif.Tick += (_, _) => RafraichirCloche();
        _minuteNotif.Start();
        _minuteEmails.Tick += async (_, _) => await EmailService.TraiterAutomatiquementAsync();
        _minuteEmails.Start();
        Loaded += async (_, _) =>
        {
            RafraichirCloche();
            await EmailService.TraiterAutomatiquementAsync();
            RafraichirCloche();
        };
        Closed += (_, _) =>
        {
            _minuteNotif.Stop();
            _minuteEmails.Stop();
            if (!_deconnexion)
                Application.Current.Shutdown();
        };
    }

    /// <summary>Crée les boutons du menu permis au rôle, regroupés par section.</summary>
    private void ConstruireMenu()
    {
        string? groupe = null;
        foreach (Entree e in _entrees.Where(x => Session.APermis(x.Roles)))
        {
            if (e.Groupe != groupe)
            {
                groupe = e.Groupe;
                panMenu.Children.Add(new TextBlock
                {
                    Text = groupe, FontSize = 10.5, FontWeight = FontWeights.SemiBold,
                    Foreground = Couleurs.Brosse("#8FA8A1"), Margin = new Thickness(8, 14, 0, 6)
                });
            }

            var contenu = new StackPanel { Orientation = Orientation.Horizontal };
            contenu.Children.Add(new TextBlock { Text = e.Icone, FontFamily = new FontFamily("Segoe MDL2 Assets"), Width = 26, VerticalAlignment = VerticalAlignment.Center });
            contenu.Children.Add(new TextBlock { Text = e.Titre, VerticalAlignment = VerticalAlignment.Center });

            var bouton = new Button { Content = contenu, Style = (Style)FindResource("BoutonMenu"), Tag = e.Titre };
            bouton.Click += (_, _) => Ouvrir(e.Titre);
            _boutons[e.Titre] = bouton;
            panMenu.Children.Add(bouton);
        }
    }

    /// <summary>Affiche une page du menu (et la met en surbrillance).</summary>
    public void Ouvrir(string titre)
    {
        Entree? e = _entrees.FirstOrDefault(x => x.Titre == titre && Session.APermis(x.Roles));
        if (e is null)
            return;

        foreach (var (nom, bouton) in _boutons)
        {
            bool actif = nom == titre;
            bouton.Background = actif ? (Brush)FindResource("Safran") : Brushes.Transparent;
            bouton.Foreground = actif ? (Brush)FindResource("Petrole") : (Brush)FindResource("MenuTexte");
            bouton.FontWeight = actif ? FontWeights.SemiBold : FontWeights.Normal;
        }

        lblTitre.Text = e.Titre;
        lblSousTitre.Text = e.Titre == "Tableau de bord"
            ? DateTime.Today.ToString("dddd d MMMM yyyy", new System.Globalization.CultureInfo("fr-FR")) + " · " + e.SousTitre
            : e.SousTitre;
        zonePage.Content = e.Creer();
        RafraichirCloche();
    }

    /// <summary>Met à jour la pastille rouge de la cloche.</summary>
    public void RafraichirCloche()
    {
        try
        {
            int n = AdminService.NombreNotifications(Session.Courant.Role);
            lblNbNotif.Text = n.ToString();
            bulleNotif.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch
        {
            bulleNotif.Visibility = Visibility.Collapsed;   // base momentanément indisponible
        }
    }

    /// <summary>La cloche mène à la page où se trouvent les notifications du rôle.</summary>
    private void Cloche_Click(object sender, RoutedEventArgs e)
    {
        string page = Session.Courant.Role switch
        {
            RoleUtilisateur.Laveur => "Lavage",
            RoleUtilisateur.Repasseur => "Repassage",
            RoleUtilisateur.Livreur => "Livraisons",
            RoleUtilisateur.Administrateur => "Notifications et emails",
            _ => "Tableau de bord"
        };
        Ouvrir(page);
    }

    private void MotDePasse_Click(object sender, RoutedEventArgs e) =>
        new MotDePasseWindow { Owner = this }.ShowDialog();

    private void Deconnexion_Click(object sender, RoutedEventArgs e)
    {
        _deconnexion = true;
        AuthService.Deconnecter();
        Close();
        ((App)Application.Current).AfficherConnexion();
    }
}
