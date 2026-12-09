// =====================================================================
//  ClientService.cs  —  Gestion des clients   (partie Membre 3, comptoir)
// ---------------------------------------------------------------------
//  RG1 : téléphone et email OBLIGATOIRES et UNIQUES (vérifié aussi par la base).
//  L'adresse est facultative, mais elle est proposée pour les livraisons.
// =====================================================================

using System.Text.RegularExpressions;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Recherche, création et modification des clients.</summary>
public static class ClientService
{
    // Même règle que la contrainte ck_client_email de la base
    private static readonly Regex FormatEmail = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    /// <summary>Tous les clients, ou ceux qui correspondent au texte (nom, téléphone, email), recherche tolérante.</summary>
    public static List<Client> Rechercher(string? texte) =>
        string.IsNullOrWhiteSpace(texte)
            ? ClientRepository.ListerTous()
            : RechercheFlexible.Filtrer(ClientRepository.ListerTous(), texte,
                c => $"{c.Nom} {c.Prenom} {c.Telephone} {c.Email}");

    /// <summary>Client par numéro de téléphone exact (dépôt rapide), ou null.</summary>
    public static Client? ParTelephone(string telephone) =>
        string.IsNullOrWhiteSpace(telephone) ? null : ClientRepository.ParTelephone(Nettoyer(telephone));

    /// <summary>Commandes d'un client, les plus récentes d'abord.</summary>
    public static List<Commande> Historique(int idClient) => CommandeRepository.ListerParClient(idClient);

    /// <summary>Total restant dû par le client sur ses commandes en cours.</summary>
    public static int ResteDu(int idClient) =>
        CommandeRepository.ListerParClient(idClient)
            .Where(c => c.Statut is not (StatutCommande.Annulee or StatutCommande.Vendue))
            .Sum(c => Math.Max(0, c.ResteAPayer));

    /// <summary>Ajoute (IdClient = 0) ou modifie un client.</summary>
    public static Resultat<Client> Enregistrer(Client client)
    {
        string? erreur = Valider(client);
        if (erreur is not null)
            return Resultat<Client>.Echec(erreur);

        client.Nom = client.Nom.Trim();
        client.Prenom = string.IsNullOrWhiteSpace(client.Prenom) ? null : client.Prenom.Trim();
        client.Telephone = Nettoyer(client.Telephone);
        client.Email = client.Email.Trim().ToLowerInvariant();
        client.Adresse = string.IsNullOrWhiteSpace(client.Adresse) ? null : client.Adresse.Trim();

        try
        {
            if (client.IdClient == 0)
            {
                client.IdClient = ClientRepository.Ajouter(client);
                return Resultat<Client>.Succes(client, "Client ajouté.");
            }

            return ClientRepository.Modifier(client)
                ? Resultat<Client>.Succes(client, "Fiche client enregistrée.")
                : Resultat<Client>.Echec("Client introuvable.");
        }
        catch (Exception ex)
        {
            return Resultat<Client>.Depuis(ex);   // doublon de téléphone / email -> message clair
        }
    }

    /// <summary>Contrôles avant enregistrement ; null si tout va bien.</summary>
    private static string? Valider(Client c)
    {
        if (string.IsNullOrWhiteSpace(c.Nom))
            return "Le nom du client est obligatoire.";
        if (Nettoyer(c.Telephone).Length < 8)
            return "Le numéro de téléphone est obligatoire (au moins 8 chiffres).";
        if (string.IsNullOrWhiteSpace(c.Email))
            return "L'adresse email est obligatoire : le client reçoit un email quand sa commande est prête.";
        if (!FormatEmail.IsMatch(c.Email.Trim()))
            return "L'adresse email n'est pas valide (exemple : nom@domaine.com).";
        return null;
    }

    /// <summary>Garde seulement les chiffres et le « + » : « 699 45 21 08 » -> « 699452108 ».</summary>
    private static string Nettoyer(string telephone) =>
        new string((telephone ?? string.Empty).Where(ch => char.IsDigit(ch) || ch == '+').ToArray());
}
