// =====================================================================
//  AtelierPage.xaml.cs  —  Files du laveur et du repasseur   (partie Membre 4)
// ---------------------------------------------------------------------
//  Les commandes express (au moins un vêtement en lavage express) sont en
//  premier et ont un cadre safran. Les notifications « nouvelle commande »
//  du rôle sont résumées dans le bandeau du haut.
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class AtelierPage : UserControl
{
    public enum Mode { Lavage, Repassage }

    /// <summary>Ce que la carte affiche (commande + texte du bouton).</summary>
    public sealed class Carte
    {
        public required Commande Commande { get; init; }
        public required string Action { get; init; }
        public string Infos => $"Déposée le {Commande.DateDepot:dd/MM HH:mm} · prête prévue le {Commande.DateRetraitPrevue:dd/MM}";
        public Brush Bordure => Commande.Prioritaire ? Couleurs.Brosse("#F4B23E") : Couleurs.Brosse("#E1E8E5");
        public Thickness Epaisseur => new(Commande.Prioritaire ? 2 : 1);
    }

    private readonly Mode _mode;

    public AtelierPage(Mode mode)
    {
        InitializeComponent();
        _mode = mode;
        Loaded += (_, _) => Charger();
    }

    private RoleUtilisateur RoleDeLaFile => _mode == Mode.Lavage ? RoleUtilisateur.Laveur : RoleUtilisateur.Repasseur;

    private void Charger()
    {
        try
        {
            if (_mode == Mode.Lavage)
            {
                var file = AtelierService.FileLavage();
                lblColonne1.Text = $"À laver ({file.Count(c => c.Statut == StatutCommande.Deposee)})";
                lblColonne2.Text = $"En lavage ({file.Count(c => c.Statut == StatutCommande.EnLavage)})";
                Remplir(liste1, lblVide1, file.Where(c => c.Statut == StatutCommande.Deposee), "Commencer le lavage");
                Remplir(liste2, lblVide2, file.Where(c => c.Statut == StatutCommande.EnLavage), "Lavage terminé → repassage");
            }
            else
            {
                var file = AtelierService.FileRepassage();
                lblColonne1.Text = $"À repasser ({file.Count})";
                Remplir(liste1, lblVide1, file, "Repassage terminé → Prête (+ email au client)");
                lblColonne2.Visibility = liste2.Visibility = lblVide2.Visibility = Visibility.Collapsed;
            }

            var notifs = AdminService.Notifications(RoleDeLaFile);
            bandeau.Visibility = notifs.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            lblBandeau.Text = $"{notifs.Count} nouvelle(s) commande(s) dans votre file : " +
                              string.Join(", ", notifs.Take(6).Select(n => n.NumeroTicket)) +
                              (notifs.Count > 6 ? "…" : string.Empty);
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    private static void Remplir(ItemsControl liste, TextBlock vide, IEnumerable<Commande> commandes, string action)
    {
        var cartes = commandes.Select(c => new Carte { Commande = c, Action = action }).ToList();
        liste.ItemsSource = cartes;
        vide.Visibility = cartes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Action_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Carte carte } bouton)
            return;

        bouton.IsEnabled = false;
        Commande c = carte.Commande;
        StatutCommande avant = c.Statut;
        Resultat r = avant switch
        {
            StatutCommande.Deposee => AtelierService.CommencerLavage(c),
            StatutCommande.EnLavage => AtelierService.TerminerLavage(c),
            StatutCommande.EnRepassage => await AtelierService.TerminerRepassageAsync(c),
            _ => Resultat.Echec("Cette commande a déjà avancé : actualisez la page.")
        };
        if (!r.Ok || avant == StatutCommande.EnRepassage)
            Ui.Afficher(r);   // on confirme surtout la fin du repassage (email)
        Charger();
    }

    private void Vues_Click(object sender, RoutedEventArgs e)
    {
        foreach (var n in AdminService.Notifications(RoleDeLaFile))
            AdminService.MarquerTraitee(n.IdNotification);
        Charger();
        (Window.GetWindow(this) as Fenetres.FenetrePrincipale)?.RafraichirCloche();
    }

    private void Actualiser_Click(object sender, RoutedEventArgs e) => Charger();
}
