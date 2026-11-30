// =====================================================================
//  Resultat.cs  —  La réponse d'une opération métier
// ---------------------------------------------------------------------
//  Toutes les méthodes de la BLL qui MODIFIENT quelque chose renvoient
//  un Resultat : Ok (vrai / faux) + un message en français à afficher.
//  Les écrans n'ont donc jamais à attraper d'exception eux-mêmes :
//
//      Resultat r = RetraitService.Retirer(id, montant, mode);
//      if (r.Ok) ... else Ui.Erreur(r.Message);
//
//  Resultat<T> transporte en plus une valeur (ex. la commande créée).
// =====================================================================

using Pressing.DAL;

namespace Pressing.BLL;

/// <summary>Réponse d'une opération : réussite ou échec, avec un message à afficher.</summary>
public record Resultat(bool Ok, string Message)
{
    public static Resultat Succes(string message) => new(true, message);
    public static Resultat Echec(string message) => new(false, message);

    /// <summary>Transforme une exception en message clair (codes PR..., doublons, connexion...).</summary>
    public static Resultat Depuis(Exception ex) => new(false, ErreurBase.Message(ex));
}

/// <summary>Réponse d'une opération qui renvoie aussi une valeur.</summary>
public record Resultat<T>(bool Ok, string Message, T? Valeur) : Resultat(Ok, Message)
{
    public static Resultat<T> Succes(T valeur, string message) => new(true, message, valeur);
    public static new Resultat<T> Echec(string message) => new(false, message, default);
    public static new Resultat<T> Depuis(Exception ex) => new(false, ErreurBase.Message(ex), default);
}
