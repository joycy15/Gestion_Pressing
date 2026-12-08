// =====================================================================
//  RecuSigne.cs  —  Les données d'un reçu signé numériquement
// ---------------------------------------------------------------------
//  Un reçu = des DONNÉES (ticket, montants, date, employé) + une SIGNATURE
//  numérique de ces données.
//
//  Le QR code imprimé sur le reçu contient simplement ce texte :
//
//      PRESSIGEST|1|PR-2026-000012|20261130143000|25350|2000|3|caissier1|A1B2C3D4|<signature>
//       └ marque   └ version  └ ticket   └ émis le   └ total └ payé └ nb articles └ émetteur └ clé └ signature
//
//  Les classes ci-dessous sont IMMUABLES (record) : une fois créées, on ne
//  peut plus les modifier. C'est l'encapsulation : personne ne peut changer
//  un montant après la signature sans que la vérification échoue.
// =====================================================================

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Pressing.Models;

/// <summary>Ce qui est signé : le contenu d'un reçu au moment de son émission.</summary>
public sealed record DonneesRecu
{
    /// <summary>Marque en tête du QR code, pour reconnaître un reçu PressiGest.</summary>
    public const string Marque = "PRESSIGEST";

    /// <summary>Version du format. Si on change le format un jour, on augmente ce nombre.</summary>
    public const int Version = 1;

    private const string FormatDate = "yyyyMMddHHmmss";
    private const char Separateur = '|';

    public string NumeroTicket { get; }
    public DateTime DateEmission { get; }
    public int Total { get; }
    public int Paye { get; }
    public int NombreArticles { get; }
    public string Emetteur { get; }

    /// <summary>Empreinte (8 caractères) de la clé publique qui vérifie la signature.</summary>
    public string IdCle { get; }

    /// <summary>Constructeur privé : on passe par <see cref="Creer"/>, qui nettoie les textes.</summary>
    private DonneesRecu(string numeroTicket, DateTime dateEmission, int total, int paye,
                        int nombreArticles, string emetteur, string idCle)
    {
        NumeroTicket = numeroTicket;
        DateEmission = dateEmission;
        Total = total;
        Paye = paye;
        NombreArticles = nombreArticles;
        Emetteur = emetteur;
        IdCle = idCle;
    }

    /// <summary>Crée les données d'un reçu. Le séparateur « | » est retiré des textes libres.</summary>
    public static DonneesRecu Creer(string numeroTicket, DateTime dateEmission, int total, int paye,
                                    int nombreArticles, string emetteur, string idCle) =>
        new(Nettoyer(numeroTicket), Tronquer(dateEmission), total, paye, nombreArticles,
            Nettoyer(emetteur), Nettoyer(idCle));

    /// <summary>
    /// Le texte EXACT qui est signé. Même données = même texte, toujours
    /// (cultures invariantes), sinon la vérification échouerait sur un autre PC.
    /// </summary>
    public string ChaineASigner() => string.Join(Separateur,
        Marque,
        Version.ToString(CultureInfo.InvariantCulture),
        NumeroTicket,
        DateEmission.ToString(FormatDate, CultureInfo.InvariantCulture),
        Total.ToString(CultureInfo.InvariantCulture),
        Paye.ToString(CultureInfo.InvariantCulture),
        NombreArticles.ToString(CultureInfo.InvariantCulture),
        Emetteur,
        IdCle);

    /// <summary>Relit les données depuis les 9 premiers morceaux du QR code.</summary>
    internal static bool TryLire(string[] morceaux, [NotNullWhen(true)] out DonneesRecu? donnees)
    {
        donnees = null;
        if (morceaux.Length < 9 || morceaux[0] != Marque ||
            morceaux[1] != Version.ToString(CultureInfo.InvariantCulture))
            return false;

        if (!DateTime.TryParseExact(morceaux[3], FormatDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date) ||
            !int.TryParse(morceaux[4], NumberStyles.None, CultureInfo.InvariantCulture, out int total) ||
            !int.TryParse(morceaux[5], NumberStyles.None, CultureInfo.InvariantCulture, out int paye) ||
            !int.TryParse(morceaux[6], NumberStyles.None, CultureInfo.InvariantCulture, out int nb))
            return false;

        donnees = new DonneesRecu(morceaux[2], date, total, paye, nb, morceaux[7], morceaux[8]);
        return true;
    }

    private static string Nettoyer(string texte) => texte.Replace(Separateur, '_').Trim();

    // On garde la seconde : le format ne contient pas les fractions de seconde
    private static DateTime Tronquer(DateTime d) => new(d.Year, d.Month, d.Day, d.Hour, d.Minute, d.Second);
}

/// <summary>Un reçu complet : ses données et la signature qui les garantit.</summary>
public sealed record RecuSigne(DonneesRecu Donnees, string Signature)
{
    /// <summary>Le texte à mettre dans le QR code : les données signées, puis la signature.</summary>
    public string VersTexteQr() => Donnees.ChaineASigner() + "|" + Signature;

    /// <summary>
    /// Relit un reçu à partir du texte d'un QR code.
    /// Faux si le texte n'est pas un reçu PressiGest bien formé.
    /// </summary>
    public static bool TryLire(string? texte, [NotNullWhen(true)] out RecuSigne? recu)
    {
        recu = null;
        if (string.IsNullOrWhiteSpace(texte))
            return false;

        string[] morceaux = texte.Trim().Split('|');
        if (morceaux.Length != 10 || string.IsNullOrWhiteSpace(morceaux[9]))
            return false;
        if (!DonneesRecu.TryLire(morceaux, out DonneesRecu? donnees))
            return false;

        recu = new RecuSigne(donnees, morceaux[9]);
        return true;
    }
}
