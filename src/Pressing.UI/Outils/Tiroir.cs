// =====================================================================
//  Tiroir.cs  —  Panneau latéral qui glisse depuis la droite
// ---------------------------------------------------------------------
//  Dans les pages « liste + détail », le tableau occupe toute la page ;
//  quand on clique une ligne, le détail s'ouvre dans un panneau (tiroir)
//  qui glisse par-dessus, à droite. La croix ✕ le referme.
//      Tiroir.Ouvrir(tiroir);   Tiroir.Fermer(tiroir);
// =====================================================================

using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Pressing.UI.Outils;

/// <summary>Ouvre et ferme un panneau latéral avec une animation de glissement.</summary>
public static class Tiroir
{
    /// <summary>Affiche le panneau en le faisant glisser depuis la droite (sans effet s'il est déjà ouvert).</summary>
    public static void Ouvrir(FrameworkElement panneau)
    {
        if (panneau.Visibility == Visibility.Visible)
            return;

        double largeur = double.IsNaN(panneau.Width) ? 420 : panneau.Width;
        var decalage = new TranslateTransform(largeur, 0);
        panneau.RenderTransform = decalage;
        panneau.Visibility = Visibility.Visible;
        decalage.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    /// <summary>Referme le panneau.</summary>
    public static void Fermer(FrameworkElement panneau) => panneau.Visibility = Visibility.Collapsed;
}
