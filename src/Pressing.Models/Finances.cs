// =====================================================================
//  Finances.cs  —  Chiffres du suivi financier (page Finances, admin)
// ---------------------------------------------------------------------
//  Ces classes ne correspondent pas à une table : elles transportent des
//  TOTAUX calculés par la base pour une période (du … au … inclus).
//
//  Vocabulaire utilisé dans l'écran :
//    - Encaissé   : argent réellement reçu sur les commandes (avances,
//                   paiements au retrait, paiements au livreur) ;
//    - Ventes     : argent des vêtements non retirés vendus par le gérant ;
//    - Recettes   : Encaissé + Ventes (tout l'argent entré dans la période) ;
//    - Facturé    : valeur des commandes DÉPOSÉES dans la période
//                   (lavages, repassages… + frais de livraison), payées ou non ;
//    - Reste à recevoir : ce que les clients doivent encore, aujourd'hui.
//  Les commandes annulées ne comptent jamais.
// =====================================================================

namespace Pressing.Models;

/// <summary>Bilan d'une période.</summary>
public class BilanFinancier
{
    public DateTime Du { get; set; }
    public DateTime Au { get; set; }

    /// <summary>Argent reçu sur les commandes pendant la période.</summary>
    public int Encaisse { get; set; }

    /// <summary>Nombre de paiements reçus.</summary>
    public int NbPaiements { get; set; }

    /// <summary>Argent des ventes de vêtements non retirés.</summary>
    public int VentesVetements { get; set; }

    /// <summary>Nombre de commandes vendues.</summary>
    public int NbVentes { get; set; }

    /// <summary>Tout l'argent entré : encaissé + ventes.</summary>
    public int Recettes => Encaisse + VentesVetements;

    /// <summary>Valeur des commandes déposées pendant la période (frais de livraison compris).</summary>
    public int Facture { get; set; }

    /// <summary>Dont frais de livraison.</summary>
    public int FraisLivraison { get; set; }

    /// <summary>Nombre de commandes déposées pendant la période.</summary>
    public int NbCommandes { get; set; }

    /// <summary>Ce que les clients doivent encore (toutes commandes en cours, à aujourd'hui).</summary>
    public int ResteARecevoir { get; set; }

    /// <summary>Encaissé par mode de paiement (espèces, Orange Money, MTN).</summary>
    public Dictionary<ModePaiement, int> ParMode { get; set; } = new();

    /// <summary>Encaissé par moment (au dépôt, au retrait, au livreur).</summary>
    public Dictionary<MomentPaiement, int> ParMoment { get; set; } = new();

    /// <summary>Facturé par service (Lavage + repassage, Express…).</summary>
    public List<MontantParLibelle> ParService { get; set; } = new();

    /// <summary>Recettes jour par jour (pour le graphique).</summary>
    public List<RecetteDuJour> ParJour { get; set; } = new();
}

/// <summary>Un montant avec son libellé et une quantité (ex. service, nombre de vêtements).</summary>
public class MontantParLibelle
{
    public string Libelle { get; set; } = string.Empty;
    public int Quantite { get; set; }
    public int Montant { get; set; }
}

/// <summary>Recettes d'une journée.</summary>
public class RecetteDuJour
{
    public DateTime Jour { get; set; }
    public int Encaisse { get; set; }
    public int Ventes { get; set; }
    public int Total => Encaisse + Ventes;
}

/// <summary>Une entrée d'argent : un paiement ou une vente de vêtements.</summary>
public class MouvementCaisse
{
    public DateTime Date { get; set; }
    public string NumeroTicket { get; set; } = string.Empty;
    public string Client { get; set; } = string.Empty;

    /// <summary>« Avance au dépôt », « Paiement au retrait », « Paiement au livreur » ou « Vente ».</summary>
    public string Nature { get; set; } = string.Empty;

    /// <summary>Mode de paiement en clair (vide pour une vente).</summary>
    public string Mode { get; set; } = string.Empty;

    public int Montant { get; set; }

    /// <summary>Employé qui a encaissé (ou vendu).</summary>
    public string Employe { get; set; } = string.Empty;
}
