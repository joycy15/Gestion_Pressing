// =====================================================================
//  TicketWindow.xaml.cs  —  Contenu et impression du ticket
// ---------------------------------------------------------------------
//  Le ticket reprend : pressing, numéro, client, date de dépôt, date
//  prévue, récupération (retrait / livraison + adresse), vêtements avec
//  leur service et leurs observations, frais, total, payé, reste.
//  Impression : PrintDialog.PrintVisual (imprimante ou « Microsoft Print to PDF »).
// =====================================================================

using System.Windows;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pressing.BLL;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI.Fenetres;

public partial class TicketWindow : Window
{
    public TicketWindow(Commande c)
    {
        InitializeComponent();

        string nom = ParametreRepository.Lire(Parametre.NomPressing) ?? "PressiGest";
        string adresse = ParametreRepository.Lire(Parametre.AdressePressing) ?? string.Empty;
        string tel = ParametreRepository.Lire(Parametre.TelephonePressing) ?? string.Empty;

        Centre(nom, 18, true);
        Centre(adresse, 11);
        Centre("Tél. " + tel, 11);
        Trait();
        Centre("REÇU DE DÉPÔT", 11);
        Centre(c.NumeroTicket, 17, true);
        Ligne("Client", c.NomClient);
        Ligne("Téléphone", c.TelephoneClient);
        Ligne("Dépôt", c.DateDepot.ToString("dd/MM/yyyy HH:mm"));
        Ligne("Prête prévue", c.DateRetraitPrevue.ToString("dd/MM/yyyy"));
        Ligne("Récupération", Libelles.De(c.ModeRecuperation));
        if (c.EstALivrer)
            Texte(c.AdresseLivraison ?? string.Empty, 11, gauche: 20);
        Trait();

        foreach (LigneCommande l in c.Lignes)
        {
            Ligne($"{l.Quantite} x {l.LibelleVetement}", Libelles.Fcfa(l.SousTotal).Replace(" FCFA", ""));
            Texte($"{l.NomService} · {Libelles.Fcfa(l.PrixUnitaire)} l'unité", 10.5, gauche: 12);
            if (!string.IsNullOrWhiteSpace(l.Observation))
                Texte(l.Observation, 10.5, gauche: 12);
        }
        if (c.EstALivrer && (c.FraisLivraison ?? 0) > 0)
            Ligne("Frais de livraison", Libelles.Fcfa(c.FraisLivraison ?? 0).Replace(" FCFA", ""));
        Trait();

        Ligne("TOTAL", Libelles.Fcfa(c.MontantTotal), gras: true);
        foreach (Paiement p in c.Paiements)
            Ligne($"Payé ({Libelles.De(p.ModePaiement)})", Libelles.Fcfa(p.Montant));
        Ligne(c.EstALivrer ? "RESTE AU LIVREUR" : "RESTE AU RETRAIT", Libelles.Fcfa(c.ResteAPayer), gras: true);
        Ligne("Statut", Libelles.De(c.StatutPaiement));
        Trait();
        Centre("Servi par : " + (Pressing.BLL.Session.Connecte?.Login ?? ""), 10.5);
        Centre("Un email vous préviendra quand", 10.5);
        Centre("votre commande sera prête.", 10.5);
        Centre("Merci de votre confiance !", 10.5);
        AjouterQrSigne(c);
    }

    // ------------------------- QR code + signature numérique -------------------------

    /// <summary>
    /// Ajoute en bas du reçu un QR code signé (ECDSA). Si la signature échoue
    /// (base inaccessible, clé illisible…), le reçu s'imprime quand même, marqué « non signé ».
    /// </summary>
    private void AjouterQrSigne(Commande c)
    {
        Trait();
        try
        {
            Pressing.BLL.Recus.RecuEmis emis = Fabrique.Recus.Emettre(c);

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(emis.ImageQr);
            image.EndInit();
            image.Freeze();

            var qr = new Image { Source = image, Width = 170, Height = 170, Margin = new Thickness(0, 4, 0, 4) };
            RenderOptions.SetBitmapScalingMode(qr, BitmapScalingMode.NearestNeighbor);   // QR bien net
            lignes.Children.Add(qr);

            Centre("Signé numériquement", 10.5, true);
            Centre("Scannez pour vérifier l'authenticité", 10);
            Centre($"Clé {emis.Recu.Donnees.IdCle} · {emis.Recu.Donnees.DateEmission:dd/MM/yyyy HH:mm:ss}", 9.5);
            Centre("Sig. " + emis.Recu.Signature[..16] + "…", 9.5);
        }
        catch (Exception ex)
        {
            Centre("Reçu non signé", 10.5, true);
            Centre(ex.Message, 9);
        }
    }

    // ------------------------- Construction du ticket -------------------------

    private void Centre(string texte, double taille, bool gras = false) =>
        lignes.Children.Add(new TextBlock
        {
            Text = texte, FontSize = taille, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
            FontWeight = gras ? FontWeights.Bold : FontWeights.Normal, Margin = new Thickness(0, 1, 0, 1)
        });

    private void Texte(string texte, double taille, double gauche = 0) =>
        lignes.Children.Add(new TextBlock
        {
            Text = texte, FontSize = taille, TextWrapping = TextWrapping.Wrap,
            Foreground = (System.Windows.Media.Brush)FindResource("TexteDoux"), Margin = new Thickness(gauche, 0, 0, 2)
        });

    private void Ligne(string gauche, string droite, bool gras = false)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var a = new TextBlock { Text = gauche, TextWrapping = TextWrapping.Wrap, FontWeight = gras ? FontWeights.Bold : FontWeights.Normal };
        var b = new TextBlock { Text = droite, FontWeight = gras ? FontWeights.Bold : FontWeights.Normal, Margin = new Thickness(8, 0, 0, 0) };
        Grid.SetColumn(b, 1);
        g.Children.Add(a);
        g.Children.Add(b);
        lignes.Children.Add(g);
    }

    private void Trait() =>
        lignes.Children.Add(new TextBlock { Text = new string('-', 38), Foreground = System.Windows.Media.Brushes.Gray, Margin = new Thickness(0, 4, 0, 4) });

    // ------------------------- Boutons -------------------------

    private void Imprimer_Click(object sender, RoutedEventArgs e)
    {
        var dialogue = new PrintDialog();
        if (dialogue.ShowDialog() == true)
            dialogue.PrintVisual(ticket, "Reçu PressiGest");
    }

    private void Fermer_Click(object sender, RoutedEventArgs e) => Close();
}
