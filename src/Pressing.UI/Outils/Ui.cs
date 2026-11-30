// =====================================================================
//  Ui.cs  —  Petits outils communs à tous les écrans
// ---------------------------------------------------------------------
//  Messages (information, erreur, confirmation), lecture d'un montant
//  saisi (« 1 500 » -> 1500), affichage d'un Resultat de la BLL.
// =====================================================================

using System.Windows;
using Pressing.BLL;

namespace Pressing.UI.Outils;

public static class Ui
{
    public static void Info(string message) =>
        MessageBox.Show(message, "PressiGest", MessageBoxButton.OK, MessageBoxImage.Information);

    public static void Erreur(string message) =>
        MessageBox.Show(message, "PressiGest", MessageBoxButton.OK, MessageBoxImage.Warning);

    public static bool Confirmer(string question) =>
        MessageBox.Show(question, "PressiGest", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <summary>Affiche le message d'un Resultat (information si Ok, avertissement sinon). Renvoie Ok.</summary>
    public static bool Afficher(Resultat r)
    {
        if (r.Ok) Info(r.Message); else Erreur(r.Message);
        return r.Ok;
    }

    /// <summary>Lit un montant entier saisi (espaces et « FCFA » acceptés). Vide = 0. Invalide = null.</summary>
    public static int? LireMontant(string? texte)
    {
        string propre = new string((texte ?? string.Empty).Where(char.IsDigit).ToArray());
        if (string.IsNullOrEmpty(propre)) return (texte ?? string.Empty).Trim().Length == 0 ? 0 : null;
        return int.TryParse(propre, out int n) ? n : null;
    }
}
