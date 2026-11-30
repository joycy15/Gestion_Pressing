using System.Windows;
using Pressing.BLL;
using Pressing.UI.Outils;

namespace Pressing.UI.Fenetres;

/// <summary>Changement du mot de passe de l'employé connecté.</summary>
public partial class MotDePasseWindow : Window
{
    public MotDePasseWindow() => InitializeComponent();

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        var r = AuthService.ChangerMotDePasse(txtAncien.Password, txtNouveau.Password, txtConfirmation.Password);
        if (Ui.Afficher(r))
            DialogResult = true;
    }
}
