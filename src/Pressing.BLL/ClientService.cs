using System.Net.Mail;
using Npgsql;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

public static class ClientService
{
    public static List<Client> ListerClients() => ClientRepository.ListerTous();

    public static List<Client> RechercherClients(string? critere)
    {
        if (string.IsNullOrWhiteSpace(critere))
            return ClientRepository.ListerTous();

        return ClientRepository.Rechercher(critere.Trim());
    }

    public static Client? ObtenirParId(int idClient) => ClientRepository.ParId(idClient);

    public static List<Commande> ObtenirHistoriqueCommandes(int idClient) =>
        CommandeRepository.ListerParClient(idClient);

    public static int CalculerResteAPayerTotal(int idClient)
    {
        var commandes = CommandeRepository.ListerParClient(idClient);
        return commandes
            .Where(c => c.Statut is not (StatutCommande.Annulee or StatutCommande.Vendue))
            .Sum(c => Math.Max(0, c.ResteAPayer));
    }

    public static (bool Succes, string Message, int IdClient) EnregistrerClient(Client client)
    {
        var erreurValidation = ValiderClient(client);
        if (erreurValidation is not null)
            return (false, erreurValidation, client.IdClient);

        NormaliserClient(client);

        try
        {
            if (client.IdClient <= 0)
            {
                int nouvelId = ClientRepository.Ajouter(client);
                client.IdClient = nouvelId;
                return (true, "Client ajouté avec succès.", nouvelId);
            }

            bool modifie = ClientRepository.Modifier(client);
            if (!modifie)
                return (false, "Client introuvable pour la modification.", client.IdClient);

            return (true, "Fiche client mise à jour avec succès.", client.IdClient);
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            return (false, "Un client avec ce numéro de téléphone ou cette adresse email existe déjà.", client.IdClient);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur lors de l'enregistrement du client : {ex.Message}", client.IdClient);
        }
    }

    private static string? ValiderClient(Client client)
    {
        if (client is null)
            return "Les informations du client sont manquantes.";

        if (string.IsNullOrWhiteSpace(client.Nom))
            return "Le nom du client est obligatoire.";

        string telephone = client.Telephone?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(telephone))
            return "Le numéro de téléphone est obligatoire.";

        string email = client.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email))
            return "L'adresse email est obligatoire.";

        if (!EstEmailValide(email))
            return "L'adresse email saisie n'est pas valide (exemple : nom@domaine.com).";

        return null;
    }

    private static bool EstEmailValide(string email)
    {
        try
        {
            var addr = new MailAddress(email);
            return addr.Address == email && email.Contains('@') && email.Split('@')[1].Contains('.');
        }
        catch
        {
            return false;
        }
    }

    private static void NormaliserClient(Client client)
    {
        client.Nom = client.Nom.Trim();
        client.Prenom = string.IsNullOrWhiteSpace(client.Prenom) ? null : client.Prenom.Trim();
        client.Telephone = client.Telephone.Trim();
        client.Email = client.Email.Trim().ToLowerInvariant();
        client.Adresse = string.IsNullOrWhiteSpace(client.Adresse) ? null : client.Adresse.Trim();
    }
}
