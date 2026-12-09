// =====================================================================
//  RecuService.cs  —  Émettre et vérifier les reçus signés
// ---------------------------------------------------------------------
//  Cette classe ne fait que COORDONNER : elle reçoit ses outils par le
//  constructeur (signature, vérification, annuaire des clés, QR code) sous
//  forme d'INTERFACES. C'est l'« injection de dépendances » : le service
//  ne dépend d'aucune technologie précise.
//
//  Émettre  : commande -> données -> signature -> QR code.
//  Vérifier : texte du QR -> signature valide ? -> la commande existe-t-elle
//             encore avec le même total ?
// =====================================================================

using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL.Recus;

/// <summary>Un reçu émis : ses données signées et l'image du QR code.</summary>
public sealed record RecuEmis(RecuSigne Recu, byte[] ImageQr);

/// <summary>Verdict d'une vérification.</summary>
public enum EtatVerification
{
    /// <summary>Signature valide et commande conforme.</summary>
    Authentique,
    /// <summary>Signature valide, mais le total de la commande a changé depuis l'émission.</summary>
    Modifie,
    /// <summary>Signature valide, mais ce ticket n'existe pas dans cette base.</summary>
    CommandeIntrouvable,
    /// <summary>La signature ne correspond pas aux données : reçu falsifié.</summary>
    Falsifie,
    /// <summary>La clé qui a signé n'est pas dans l'annuaire de ce pressing.</summary>
    CleInconnue,
    /// <summary>Le texte n'est pas un reçu PressiGest.</summary>
    Illisible
}

/// <summary>Résultat complet d'une vérification, prêt à être affiché.</summary>
public sealed record ResultatVerification(EtatVerification Etat, string Message, RecuSigne? Recu, Commande? Commande)
{
    /// <summary>Vrai si la signature elle-même est valide (même si la commande a changé depuis).</summary>
    public bool SignatureValide =>
        Etat is EtatVerification.Authentique or EtatVerification.Modifie or EtatVerification.CommandeIntrouvable;
}

/// <summary>Émet et vérifie les reçus signés numériquement.</summary>
public sealed class RecuService
{
    private readonly ISignataire _signataire;
    private readonly IVerificateurSignature _verificateur;
    private readonly IRegistreCles _registre;
    private readonly IGenerateurQr _qr;
    private bool _clePubliee;

    public RecuService(ISignataire signataire, IVerificateurSignature verificateur,
                       IRegistreCles registre, IGenerateurQr qr)
    {
        _signataire = signataire;
        _verificateur = verificateur;
        _registre = registre;
        _qr = qr;
    }

    /// <summary>Signe le reçu d'une commande et dessine son QR code.</summary>
    public RecuEmis Emettre(Commande commande)
    {
        // La clé publique doit être dans l'annuaire AVANT qu'un reçu signé soit imprimé
        if (!_clePubliee)
        {
            _registre.Publier(_signataire.IdCle, _signataire.ClePublique);
            _clePubliee = true;
        }

        var donnees = DonneesRecu.Creer(
            commande.NumeroTicket,
            DateTime.Now,
            commande.MontantTotal,
            commande.MontantPaye,
            commande.Lignes.Sum(l => l.Quantite),
            Session.Connecte?.Login ?? "inconnu",
            _signataire.IdCle);

        var recu = new RecuSigne(donnees, _signataire.Signer(donnees.ChaineASigner()));
        return new RecuEmis(recu, _qr.GenererPng(recu.VersTexteQr()));
    }

    /// <summary>Vérifie le texte lu dans un QR code.</summary>
    public ResultatVerification Verifier(string? texteQr)
    {
        if (!RecuSigne.TryLire(texteQr, out RecuSigne? recu))
            return new(EtatVerification.Illisible,
                       "Ce code n'est pas un reçu PressiGest (ou il a été mal copié).", null, null);

        string? clePublique = _registre.Chercher(recu.Donnees.IdCle);
        if (clePublique is null)
            return new(EtatVerification.CleInconnue,
                       $"La clé {recu.Donnees.IdCle} n'est pas dans l'annuaire de ce pressing : ce reçu n'a pas été émis ici.",
                       recu, null);

        // On re-calcule le texte signé à partir des données lues : si une valeur a été
        // changée, la signature ne correspond plus.
        if (!_verificateur.Verifier(recu.Donnees.ChaineASigner(), recu.Signature, clePublique))
            return new(EtatVerification.Falsifie,
                       "ATTENTION : la signature ne correspond pas aux données. Ce reçu a été modifié ou falsifié.",
                       recu, null);

        Commande? commande = CommandeRepository.ParTicket(recu.Donnees.NumeroTicket);
        if (commande is null)
            return new(EtatVerification.CommandeIntrouvable,
                       "La signature est valide, mais ce ticket n'existe pas dans la base de ce pressing.",
                       recu, null);

        if (commande.MontantTotal != recu.Donnees.Total)
            return new(EtatVerification.Modifie,
                       "Reçu authentique, mais le total de la commande a changé depuis son émission " +
                       "(par exemple : frais de livraison ajoutés ou retirés).",
                       recu, commande);

        return new(EtatVerification.Authentique,
                   "Reçu authentique : la signature est valide et la commande correspond.", recu, commande);
    }
}
