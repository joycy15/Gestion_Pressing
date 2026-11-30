using Pressing.UI.Forms;

namespace Pressing.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var connexion = new ConnexionForm();
        if (connexion.ShowDialog() != DialogResult.OK || connexion.UtilisateurConnecte is null)
            return;

        Application.Run(new ComptoirForm(connexion.UtilisateurConnecte));
    }
}
