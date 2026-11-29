// =====================================================================
//  Convertisseurs.cs  —  Transforment une valeur en affichage (XAML)
// ---------------------------------------------------------------------
//  StatutVersFond / StatutVersEncre : couleurs de la pastille de statut
//  EnumVersLibelle : « EnLavage » -> « En lavage » (via Libelles.De)
//  MontantVersFcfa : 2500 -> « 2 500 FCFA »
// =====================================================================

using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Pressing.Models;

namespace Pressing.UI.Outils;

/// <summary>Couleurs des statuts (charte de la maquette).</summary>
public static class Couleurs
{
    public static SolidColorBrush Brosse(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

    public static (string Fond, string Encre) DeStatut(StatutCommande s) => s switch
    {
        StatutCommande.Deposee     => ("#FCEFD3", "#8A5A00"),
        StatutCommande.EnLavage    => ("#DDEBF3", "#1D5674"),
        StatutCommande.EnRepassage => ("#EAE3F4", "#5B3F8C"),
        StatutCommande.Prete       => ("#D8F0E6", "#087A5B"),
        StatutCommande.Avertie     => ("#FBE4DF", "#C2412F"),
        StatutCommande.EnLivraison => ("#12332F", "#FFFFFF"),
        StatutCommande.Vendue      => ("#C2412F", "#FFFFFF"),
        _                          => ("#E6EAE9", "#4B5653")   // Retirée, Livrée, Annulée
    };
}

public class StatutVersFond : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is StatutCommande s ? Couleurs.Brosse(Couleurs.DeStatut(s).Fond) : Brushes.Transparent;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class StatutVersEncre : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is StatutCommande s ? Couleurs.Brosse(Couleurs.DeStatut(s).Encre) : Brushes.Black;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Libellé français de n'importe quelle énumération du projet.</summary>
public class EnumVersLibelle : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        StatutCommande s   => Libelles.De(s),
        StatutPaiement p   => Libelles.De(p),
        ModePaiement m     => Libelles.De(m),
        MomentPaiement m   => Libelles.De(m),
        ModeRecuperation m => Libelles.De(m),
        RoleUtilisateur r  => Libelles.De(r),
        Circuit c          => Libelles.De(c),
        TypeEmail t        => Libelles.De(t),
        ResultatEmail r    => Libelles.De(r),
        TypeNotification t => Libelles.De(t),
        null               => string.Empty,
        _                  => value.ToString() ?? string.Empty
    };
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class MontantVersFcfa : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is int montant ? Libelles.Fcfa(montant) : string.Empty;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
