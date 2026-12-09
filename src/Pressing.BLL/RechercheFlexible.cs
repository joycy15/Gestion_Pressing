// =====================================================================
//  RechercheFlexible.cs  —  Recherche tolérante (début de mot, fautes de frappe)
// ---------------------------------------------------------------------
//  Exemple : on tape « belvy » ; sont trouvés « Belvianne », « Belvo »,
//  « Belvino » (même début), ainsi que « Belvy » ou « Belvi » (faute de frappe).
//
//  Règles, pour chaque mot tapé et chaque mot du texte (sans accents, sans
//  majuscules) — tous les mots tapés doivent être retrouvés :
//    1. le mot du texte COMMENCE par le mot tapé ou le CONTIENT      -> trouvé
//    2. ils ont le même début, sauf la dernière lettre tapée          -> trouvé
//       (belvy / belvianne : « belv » en commun)
//    3. ils diffèrent d'une faute de frappe (1 lettre, 2 si le mot
//       tapé a 6 lettres ou plus)                                     -> trouvé
//  Les résultats sont classés : les meilleures correspondances d'abord.
// =====================================================================

using System.Globalization;
using System.Text;

namespace Pressing.BLL;

/// <summary>Recherche tolérante dans une liste, calculée en C#.</summary>
public static class RechercheFlexible
{
    /// <summary>Garde les éléments qui correspondent à la recherche, les meilleurs d'abord.</summary>
    public static List<T> Filtrer<T>(IEnumerable<T> elements, string? recherche, Func<T, string> texte)
    {
        string[] mots = Mots(recherche);
        if (mots.Length == 0)
            return elements.ToList();

        return elements
            .Select((e, i) => (Element: e, Score: Score(mots, Mots(texte(e))), Ordre: i))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score).ThenBy(x => x.Ordre)   // à score égal : ordre d'origine
            .Select(x => x.Element)
            .ToList();
    }

    /// <summary>Note de correspondance : 0 = pas trouvé ; plus c'est haut, meilleure est la correspondance.</summary>
    private static int Score(string[] tapes, string[] motsTexte)
    {
        int total = 0;
        foreach (string t in tapes)
        {
            int meilleur = 0;
            foreach (string w in motsTexte)
                meilleur = Math.Max(meilleur, ScoreMot(t, w));
            if (meilleur == 0)
                return 0;               // un mot tapé introuvable : l'élément est écarté
            total += meilleur;
        }
        return total;
    }

    private static int ScoreMot(string t, string w)
    {
        if (w.StartsWith(t, StringComparison.Ordinal)) return 5;
        if (w.Contains(t, StringComparison.Ordinal)) return 4;

        int prefixe = PrefixeCommun(t, w);
        if (t.Length >= 3 && prefixe >= Math.Max(2, t.Length - 1)) return 3;

        if (t.Length >= 4)
        {
            int tolerance = t.Length >= 6 ? 2 : 1;
            string debut = w.Length > t.Length ? w[..t.Length] : w;
            if (Distance(t, debut) <= tolerance) return 2;
        }
        return 0;
    }

    private static int PrefixeCommun(string a, string b)
    {
        int n = 0;
        while (n < a.Length && n < b.Length && a[n] == b[n]) n++;
        return n;
    }

    /// <summary>Distance de Levenshtein : nombre minimal de lettres à ajouter, retirer ou changer.</summary>
    private static int Distance(string a, string b)
    {
        var precedent = new int[b.Length + 1];
        var courant = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) precedent[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            courant[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int cout = a[i - 1] == b[j - 1] ? 0 : 1;
                courant[j] = Math.Min(Math.Min(courant[j - 1] + 1, precedent[j] + 1), precedent[j - 1] + cout);
            }
            (precedent, courant) = (courant, precedent);
        }
        return precedent[b.Length];
    }

    /// <summary>Découpe en mots, en minuscules et sans accents (« Élodie » devient « elodie »).</summary>
    private static string[] Mots(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return Array.Empty<string>();

        var sb = new StringBuilder();
        foreach (char c in texte.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }
        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
