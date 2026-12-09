// =====================================================================
//  VerificationRecuPage.xaml.cs  —  Vérifier un reçu signé (QR code)
// ---------------------------------------------------------------------
//  Le texte du QR est confié à RecuService.Verifier (BLL) ; la page ne fait
//  qu'afficher le verdict : vert = authentique, orange = modifié depuis,
//  rouge = falsifié / inconnu / illisible.
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Pressing.BLL;
using Pressing.BLL.Recus;
using Pressing.Models;

namespace Pressing.UI.Pages;

public partial class VerificationRecuPage : UserControl
{
    public VerificationRecuPage() => InitializeComponent();

    private void Qr_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            Verifier();
        }
    }

    private void Verifier_Click(object sender, RoutedEventArgs e) => Verifier();

    private void Effacer_Click(object sender, RoutedEventArgs e)
    {
        txtQr.Clear();
        cadreVerdict.Visibility = Visibility.Collapsed;
        txtQr.Focus();
    }

    private void Verifier()
    {
        ResultatVerification r;
        try
        {
            r = Fabrique.Recus.Verifier(txtQr.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Vérification impossible : " + ex.Message, "PressiGest", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        (string titre, string brosse) = r.Etat switch
        {
            EtatVerification.Authentique => ("✔ Reçu authentique", "Menthe"),
            EtatVerification.Modifie => ("⚠ Authentique mais commande modifiée", "Safran"),
            EtatVerification.CommandeIntrouvable => ("⚠ Signature valide, commande introuvable", "Safran"),
            EtatVerification.Falsifie => ("✘ Reçu falsifié", "Corail"),
            EtatVerification.CleInconnue => ("✘ Clé de signature inconnue", "Corail"),
            _ => ("✘ Code illisible", "Corail")
        };

        lblVerdict.Text = titre;
        lblVerdict.Foreground = (Brush)FindResource(brosse);
        lblMessage.Text = r.Message;

        panDetails.Children.Clear();
        if (r.Recu is not null && r.Etat != EtatVerification.Falsifie)
        {
            DonneesRecu d = r.Recu.Donnees;
            Ajouter("Ticket", d.NumeroTicket);
            Ajouter("Émis le", d.DateEmission.ToString("dd/MM/yyyy HH:mm:ss"));
            Ajouter("Émis par", d.Emetteur);
            Ajouter("Articles", d.NombreArticles.ToString());
            Ajouter("Total au reçu", Libelles.Fcfa(d.Total));
            Ajouter("Payé au reçu", Libelles.Fcfa(d.Paye));
        }
        if (r.Commande is not null)
        {
            Ajouter("Client", r.Commande.NomClient);
            Ajouter("Statut actuel", Libelles.De(r.Commande.Statut));
            Ajouter("Total actuel", Libelles.Fcfa(r.Commande.MontantTotal));
        }
        cadreVerdict.Visibility = Visibility.Visible;
    }

    private void Ajouter(string libelle, string valeur)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        var a = new TextBlock { Text = libelle, Foreground = (Brush)FindResource("TexteDoux") };
        var b = new TextBlock { Text = valeur, FontWeight = FontWeights.SemiBold };
        Grid.SetColumn(b, 1);
        g.Children.Add(a);
        g.Children.Add(b);
        panDetails.Children.Add(g);
    }
}
