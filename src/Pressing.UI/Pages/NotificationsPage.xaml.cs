// =====================================================================
//  NotificationsPage.xaml.cs  —  Alertes et journal des emails   (partie Membre 5)
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Fenetres;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class NotificationsPage : UserControl
{
    /// <summary>Une alerte telle qu'affichée (notification + textes).</summary>
    public sealed class Alerte
    {
        public required Notification Notification { get; init; }
        public string Titre => Notification.Type == TypeNotification.EmailEchec ? "Email non envoyé" : "À vendre";
        public Brush Couleur => Couleurs.Brosse(Notification.Type == TypeNotification.EmailEchec ? "#C2412F" : "#8A5A00");
        public string Texte => $"{Notification.NumeroTicket} · {Notification.NomClient} ({Notification.TelephoneClient})";
        public string Quand => Notification.DateCreation.ToString("dd/MM/yyyy HH:mm");
        public string Action => Notification.Type == TypeNotification.EmailEchec ? "Renvoyer l'email" : "Ouvrir les ventes";
    }

    public NotificationsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => Charger();
    }

    private List<EmailEnvoye> _journal = new();

    private void Charger()
    {
        try
        {
            var alertes = AdminService.Notifications(RoleUtilisateur.Administrateur)
                                      .Select(n => new Alerte { Notification = n }).ToList();
            listeAlertes.ItemsSource = alertes;
            lblAlertes.Text = $"Alertes ({alertes.Count})";
            lblAucune.Visibility = alertes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            _journal = EmailService.Journal();
            grilleJournal.ItemsSource = _journal;
            lblResume.Text = $"{_journal.Count(e => !e.EstEnEchec)} envoyé(s) · {_journal.Count(e => e.EstEnEchec)} en échec · " +
                             "le mot de passe SMTP est dans appsettings.json, jamais dans la base.";
            (Window.GetWindow(this) as FenetrePrincipale)?.RafraichirCloche();
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    private async void Action_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Alerte a } bouton) return;

        if (a.Notification.Type != TypeNotification.EmailEchec)
        {
            (Window.GetWindow(this) as FenetrePrincipale)?.Ouvrir("Ventes");
            return;
        }

        // Le type de l'email à renvoyer est celui du dernier échec de cette commande
        TypeEmail type = _journal.FirstOrDefault(j => j.IdCommande == a.Notification.IdCommande && j.EstEnEchec)?.Type
                         ?? TypeEmail.Pret;
        bouton.IsEnabled = false;
        Resultat r = await EmailService.RenvoyerAsync(a.Notification.IdCommande, type);
        if (r.Ok)
            AdminService.MarquerTraitee(a.Notification.IdNotification);
        Ui.Afficher(r);
        Charger();
    }

    private void Traitee_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Alerte a })
        {
            AdminService.MarquerTraitee(a.Notification.IdNotification);
            Charger();
        }
    }

    private async void RenvoyerJournal_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: EmailEnvoye email } bouton) return;
        if (!Ui.Confirmer($"Renvoyer l'email « {Libelles.De(email.Type)} » pour {email.NumeroTicket} ?")) return;
        bouton.IsEnabled = false;
        Ui.Afficher(await EmailService.RenvoyerAsync(email.IdCommande, email.Type));
        Charger();
    }

    private async void Traiter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b) b.IsEnabled = false;
        string bilan = await EmailService.TraiterAutomatiquementAsync();
        Ui.Info(bilan);
        if (sender is Button b2) b2.IsEnabled = true;
        Charger();
    }
}
