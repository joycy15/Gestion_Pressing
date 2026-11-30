// =====================================================================
//  ConnexionWindow.xaml.cs  —  Logique de l'écran de connexion
// ---------------------------------------------------------------------
//  Appelle AuthService.Connecter. Si c'est bon, la fenêtre se ferme avec
//  DialogResult = true et App ouvre la fenêtre principale.
// =====================================================================

using System.Windows;
using Pressing.BLL;

namespace Pressing.UI.Fenetres;

public partial class ConnexionWindow : Window
{
    public ConnexionWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => txtLogin.Focus();
    }

    private void Connexion_Click(object sender, RoutedEventArgs e)
    {
        btnConnexion.IsEnabled = false;
        var r = AuthService.Connecter(txtLogin.Text.Trim(), txtMotDePasse.Password);
        btnConnexion.IsEnabled = true;

        if (r.Ok)
        {
            DialogResult = true;   // ferme la fenêtre
        }
        else
        {
            lblErreur.Text = r.Message;
            txtMotDePasse.Clear();
            txtMotDePasse.Focus();
        }
    }
}
