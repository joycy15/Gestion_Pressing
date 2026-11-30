// =====================================================================
//  App.xaml.cs  —  Démarrage de l'application
// ---------------------------------------------------------------------
//  1. Vérifie que la base répond (appsettings.json + PostgreSQL démarré).
//  2. Ouvre la fenêtre de connexion.
//  3. Après connexion, ouvre la fenêtre principale (FenetrePrincipale) ; à la déconnexion,
//     on revient à la connexion. Fermer la connexion quitte l'application.
//  Toute erreur non prévue est affichée proprement au lieu de fermer l'appli.
// =====================================================================

using System.Windows;
using System.Windows.Threading;
using Pressing.DAL;
using Pressing.UI.Fenetres;

namespace Pressing.UI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += ErreurNonPrevue;

        if (!Database.TesterConnexion(out string erreur))
        {
            MessageBox.Show(erreur + "\n\nL'application va se fermer.", "PressiGest - base de données",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        AfficherConnexion();
    }

    /// <summary>Montre la connexion ; si elle réussit, ouvre la fenêtre principale.</summary>
    public void AfficherConnexion()
    {
        var connexion = new ConnexionWindow();
        if (connexion.ShowDialog() == true)
        {
            var principale = new FenetrePrincipale();
            MainWindow = principale;
            principale.Show();
        }
        else
        {
            Shutdown();
        }
    }

    private void ErreurNonPrevue(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(ErreurBase.Message(e.Exception), "PressiGest - erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
