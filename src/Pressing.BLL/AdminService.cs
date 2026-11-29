// =====================================================================
//  AdminService.cs  —  Paramétrage par l'administrateur   (partie Membre 2)
// ---------------------------------------------------------------------
//  Comptes des employés, services, types de vêtements, grille de tarifs,
//  paramètres (délais, frais de livraison, pressing, SMTP).
//  Tout est réservé à l'administrateur (RG2) : on ne crée PAS de compte
//  depuis l'écran de connexion.
//  On ne supprime ni employé, ni service, ni vêtement : on les DÉSACTIVE.
// =====================================================================

using Pressing.BLL.Securite;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.BLL;

/// <summary>Opérations réservées à l'administrateur.</summary>
public static class AdminService
{
    private static Resultat? Refuse() =>
        Session.APermis() ? null : Resultat.Echec("Action réservée à l'administrateur.");


    // ---------------------------- Employés ----------------------------

    public static List<Utilisateur> Utilisateurs() => UtilisateurRepository.ListerTous();

    /// <summary>Crée un compte (mot de passe haché ici, jamais stocké en clair).</summary>
    public static Resultat CreerUtilisateur(string nom, string login, string motDePasse, RoleUtilisateur role)
    {
        if (Refuse() is Resultat r) return r;
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(login))
            return Resultat.Echec("Le nom et l'identifiant sont obligatoires.");
        if (motDePasse.Length < MotDePasse.LongueurMinimale)
            return Resultat.Echec($"Le mot de passe doit faire au moins {MotDePasse.LongueurMinimale} caractères.");
        try
        {
            if (UtilisateurRepository.LoginExiste(login))
                return Resultat.Echec("Cet identifiant est déjà pris.");
            var (hash, sel) = MotDePasse.Hacher(motDePasse);
            UtilisateurRepository.Ajouter(new Utilisateur
            {
                Nom = nom.Trim(), Login = login.Trim(), MotDePasseHash = hash, Sel = sel, Role = role, Actif = true
            });
            return Resultat.Succes($"Compte « {login.Trim()} » créé.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    /// <summary>Modifie nom, identifiant, rôle et état ; protège le dernier administrateur actif.</summary>
    public static Resultat ModifierUtilisateur(Utilisateur u)
    {
        if (Refuse() is Resultat r) return r;
        try
        {
            Utilisateur? avant = UtilisateurRepository.ParId(u.IdUtilisateur);
            if (avant is null)
                return Resultat.Echec("Compte introuvable.");

            bool perdAdmin = avant.Role == RoleUtilisateur.Administrateur && avant.Actif &&
                             (u.Role != RoleUtilisateur.Administrateur || !u.Actif);
            if (perdAdmin && UtilisateurRepository.CompterAdministrateursActifs() <= 1)
                return Resultat.Echec("Impossible : c'est le dernier administrateur actif.");
            if (UtilisateurRepository.LoginExiste(u.Login, u.IdUtilisateur))
                return Resultat.Echec("Cet identifiant est déjà pris.");

            UtilisateurRepository.Modifier(u);
            return Resultat.Succes("Compte enregistré.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    /// <summary>L'administrateur donne un nouveau mot de passe à un employé.</summary>
    public static Resultat ReinitialiserMotDePasse(int idUtilisateur, string nouveau)
    {
        if (Refuse() is Resultat r) return r;
        if (nouveau.Length < MotDePasse.LongueurMinimale)
            return Resultat.Echec($"Le mot de passe doit faire au moins {MotDePasse.LongueurMinimale} caractères.");
        try
        {
            var (hash, sel) = MotDePasse.Hacher(nouveau);
            UtilisateurRepository.ChangerMotDePasse(idUtilisateur, hash, sel);
            return Resultat.Succes("Mot de passe réinitialisé.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }


    // ---------------------------- Catalogue ----------------------------

    public static List<Service> Services() => CatalogueRepository.ListerServices(actifsSeulement: false);
    public static List<TypeVetement> Vetements() => CatalogueRepository.ListerTypesVetement(actifsSeulement: false);
    public static List<Tarif> Tarifs() => CatalogueRepository.ListerTousLesTarifs();

    public static Resultat EnregistrerService(Service s)
    {
        if (Refuse() is Resultat r) return r;
        if (string.IsNullOrWhiteSpace(s.Nom)) return Resultat.Echec("Le nom du service est obligatoire.");
        if (s.DelaiJours < 0) return Resultat.Echec("Le délai ne peut pas être négatif.");
        try
        {
            if (s.IdService == 0) s.IdService = CatalogueRepository.AjouterService(s);
            else CatalogueRepository.ModifierService(s);
            return Resultat.Succes($"Service « {s.Nom} » enregistré.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    public static Resultat EnregistrerVetement(TypeVetement v)
    {
        if (Refuse() is Resultat r) return r;
        if (string.IsNullOrWhiteSpace(v.Libelle)) return Resultat.Echec("Le libellé est obligatoire.");
        try
        {
            if (v.IdTypeVetement == 0) v.IdTypeVetement = CatalogueRepository.AjouterTypeVetement(v.Libelle);
            else CatalogueRepository.ModifierTypeVetement(v);
            return Resultat.Succes($"Vêtement « {v.Libelle} » enregistré.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    public static Resultat EnregistrerTarif(int idTypeVetement, int idService, int prix)
    {
        if (Refuse() is Resultat r) return r;
        if (prix <= 0) return Resultat.Echec("Le prix doit être supérieur à 0.");
        try
        {
            CatalogueRepository.EnregistrerTarif(idTypeVetement, idService, prix);
            return Resultat.Succes("Tarif enregistré.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }

    public static Resultat SupprimerTarif(int idTypeVetement, int idService)
    {
        if (Refuse() is Resultat r) return r;
        try
        {
            CatalogueRepository.SupprimerTarif(idTypeVetement, idService);
            return Resultat.Succes("Tarif supprimé : ce vêtement n'est plus proposé pour ce service.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }


    // ---------------------------- Paramètres ----------------------------

    public static List<Parametre> Parametres() => ParametreRepository.ListerTous();

    /// <summary>Enregistre plusieurs réglages ; les délais et frais doivent être des nombres.</summary>
    public static Resultat EnregistrerParametres(IEnumerable<Parametre> parametres)
    {
        if (Refuse() is Resultat r) return r;
        string[] numeriques = { Parametre.DelaiAvertissementJours, Parametre.DelaiGraceJours, Parametre.SmtpPort, Parametre.FraisLivraison };
        foreach (Parametre p in parametres)
        {
            if (numeriques.Contains(p.Cle) && (!int.TryParse(p.Valeur, out int n) || n < 0))
                return Resultat.Echec($"« {p.Description ?? p.Cle} » doit être un nombre positif.");
        }
        try
        {
            foreach (Parametre p in parametres)
                ParametreRepository.Modifier(p.Cle, p.Valeur);
            return Resultat.Succes("Paramètres enregistrés.");
        }
        catch (Exception ex) { return Resultat.Depuis(ex); }
    }


    // ---------------------------- Tableau de bord ----------------------------

    public static Dictionary<StatutCommande, int> CommandesParStatut() => StatistiquesRepository.CompterParStatut();
    public static Dictionary<ModePaiement, int> EncaisseDuJour() => StatistiquesRepository.EncaisseParMode(DateTime.Today);
    public static List<Notification> Notifications(RoleUtilisateur role) => NotificationRepository.ListerNonTraitees(role);
    public static int NombreNotifications(RoleUtilisateur role) => NotificationRepository.CompterNonTraitees(role);
    public static void MarquerTraitee(int idNotification) => NotificationRepository.MarquerTraitee(idNotification);
}
