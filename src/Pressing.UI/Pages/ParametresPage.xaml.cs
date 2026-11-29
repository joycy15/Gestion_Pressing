// =====================================================================
//  ParametresPage.xaml.cs  —  Administration   (partie Membre 2)
// ---------------------------------------------------------------------
//  Chaque onglet suit le même schéma : une grille à gauche, un formulaire
//  à droite. Choisir une ligne remplit le formulaire ; « Nouveau » le vide.
//  Toutes les règles (droits, longueur du mot de passe, dernier admin…)
//  sont vérifiées dans AdminService, pas ici.
// =====================================================================

using System.Windows;
using System.Windows.Controls;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;

namespace Pressing.UI.Pages;

public partial class ParametresPage : UserControl
{
    private Utilisateur? _utilisateur;
    private Service? _service;
    private TypeVetement? _vetement;
    private List<Tarif> _tarifs = new();
    private bool _pret;

    public ParametresPage()
    {
        InitializeComponent();
        cmbRole.ItemsSource = Enum.GetValues<RoleUtilisateur>().Select(r => Libelles.De(r)).ToList();
        cmbCircuit.ItemsSource = Enum.GetValues<Circuit>().Select(c => Libelles.De(c)).ToList();
        _pret = true;
        Loaded += (_, _) => ToutCharger();
    }

    private void ToutCharger()
    {
        try
        {
            grilleUtilisateurs.ItemsSource = AdminService.Utilisateurs();
            NouvelUtilisateur_Click(this, new RoutedEventArgs());

            var services = AdminService.Services();
            var vetements = AdminService.Vetements();
            grilleServices.ItemsSource = services;
            grilleVetements.ItemsSource = vetements;
            NouveauService_Click(this, new RoutedEventArgs());
            NouveauVetement_Click(this, new RoutedEventArgs());

            cmbTarifService.ItemsSource = services;
            cmbTarifVetement.ItemsSource = vetements;
            var filtre = new List<string> { "Tous les services" };
            filtre.AddRange(services.Select(s => s.Nom));
            int avant = Math.Max(0, cmbFiltreService.SelectedIndex);
            cmbFiltreService.ItemsSource = filtre;
            cmbFiltreService.SelectedIndex = Math.Min(avant, filtre.Count - 1);
            ChargerTarifs();

            grilleParametres.ItemsSource = AdminService.Parametres();
        }
        catch (Exception ex)
        {
            Ui.Erreur(Pressing.DAL.ErreurBase.Message(ex));
        }
    }

    // ============================ Employés ============================

    private void Utilisateur_Selection(object sender, SelectionChangedEventArgs e)
    {
        if (grilleUtilisateurs.SelectedItem is not Utilisateur u) return;
        _utilisateur = u;
        lblFormUtilisateur.Text = $"Modifier « {u.Login} »";
        txtNomU.Text = u.Nom;
        txtLogin.Text = u.Login;
        cmbRole.SelectedIndex = (int)u.Role;
        chkActifU.IsChecked = u.Actif;
        txtMdpU.Clear();
        lblMdp.Text = "Nouveau mot de passe (pour réinitialiser)";
        btnReinit.Visibility = Visibility.Visible;
    }

    private void NouvelUtilisateur_Click(object sender, RoutedEventArgs e)
    {
        _utilisateur = null;
        grilleUtilisateurs.SelectedItem = null;
        lblFormUtilisateur.Text = "Nouvel employé";
        txtNomU.Clear();
        txtLogin.Clear();
        cmbRole.SelectedIndex = (int)RoleUtilisateur.Caissier;
        chkActifU.IsChecked = true;
        txtMdpU.Clear();
        lblMdp.Text = "Mot de passe (6 caractères minimum)";
        btnReinit.Visibility = Visibility.Collapsed;
    }

    private void EnregistrerUtilisateur_Click(object sender, RoutedEventArgs e)
    {
        var role = (RoleUtilisateur)Math.Max(0, cmbRole.SelectedIndex);
        Resultat r;
        if (_utilisateur is null)
        {
            r = AdminService.CreerUtilisateur(txtNomU.Text, txtLogin.Text, txtMdpU.Password, role);
        }
        else
        {
            // On envoie une copie : si la base refuse, la grille garde les anciennes valeurs
            var modifie = new Utilisateur
            {
                IdUtilisateur = _utilisateur.IdUtilisateur,
                Nom = txtNomU.Text.Trim(),
                Login = txtLogin.Text.Trim(),
                Role = role,
                Actif = chkActifU.IsChecked == true
            };
            if (string.IsNullOrWhiteSpace(modifie.Nom) || string.IsNullOrWhiteSpace(modifie.Login))
            {
                Ui.Erreur("Le nom et l'identifiant sont obligatoires.");
                return;
            }
            r = AdminService.ModifierUtilisateur(modifie);
        }
        if (Ui.Afficher(r))
            ToutCharger();
    }

    private void Reinitialiser_Click(object sender, RoutedEventArgs e)
    {
        if (_utilisateur is null) return;
        if (!Ui.Confirmer($"Donner ce nouveau mot de passe à « {_utilisateur.Login} » ?")) return;
        if (Ui.Afficher(AdminService.ReinitialiserMotDePasse(_utilisateur.IdUtilisateur, txtMdpU.Password)))
            txtMdpU.Clear();
    }

    // ============================ Services ============================

    private void Service_Selection(object sender, SelectionChangedEventArgs e)
    {
        if (grilleServices.SelectedItem is not Service s) return;
        _service = s;
        lblFormService.Text = $"Modifier « {s.Nom} »";
        txtNomS.Text = s.Nom;
        cmbCircuit.SelectedIndex = (int)s.Circuit;
        txtDelai.Text = s.DelaiJours.ToString();
        chkPrioritaire.IsChecked = s.Prioritaire;
        chkActifS.IsChecked = s.Actif;
    }

    private void NouveauService_Click(object sender, RoutedEventArgs e)
    {
        _service = null;
        grilleServices.SelectedItem = null;
        lblFormService.Text = "Nouveau service";
        txtNomS.Clear();
        cmbCircuit.SelectedIndex = 0;
        txtDelai.Text = "3";
        chkPrioritaire.IsChecked = false;
        chkActifS.IsChecked = true;
    }

    private void EnregistrerService_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(txtDelai.Text.Trim(), out int delai))
        {
            Ui.Erreur("Le délai doit être un nombre de jours.");
            return;
        }
        var s = new Service
        {
            IdService = _service?.IdService ?? 0,
            Nom = txtNomS.Text.Trim(),
            Circuit = (Circuit)Math.Max(0, cmbCircuit.SelectedIndex),
            DelaiJours = delai,
            Prioritaire = chkPrioritaire.IsChecked == true,
            Actif = chkActifS.IsChecked == true
        };
        if (Ui.Afficher(AdminService.EnregistrerService(s)))
            ToutCharger();
    }

    // ============================ Vêtements ============================

    private void Vetement_Selection(object sender, SelectionChangedEventArgs e)
    {
        if (grilleVetements.SelectedItem is not TypeVetement v) return;
        _vetement = v;
        lblFormVetement.Text = $"Modifier « {v.Libelle} »";
        txtLibelle.Text = v.Libelle;
        chkActifV.IsChecked = v.Actif;
    }

    private void NouveauVetement_Click(object sender, RoutedEventArgs e)
    {
        _vetement = null;
        grilleVetements.SelectedItem = null;
        lblFormVetement.Text = "Nouveau vêtement";
        txtLibelle.Clear();
        chkActifV.IsChecked = true;
    }

    private void EnregistrerVetement_Click(object sender, RoutedEventArgs e)
    {
        var v = new TypeVetement
        {
            IdTypeVetement = _vetement?.IdTypeVetement ?? 0,
            Libelle = txtLibelle.Text.Trim(),
            Actif = chkActifV.IsChecked == true
        };
        if (Ui.Afficher(AdminService.EnregistrerVetement(v)))
            ToutCharger();
    }

    // ============================ Tarifs ============================

    private void ChargerTarifs()
    {
        _tarifs = AdminService.Tarifs();
        string? service = cmbFiltreService.SelectedIndex > 0 ? cmbFiltreService.SelectedItem as string : null;
        grilleTarifs.ItemsSource = service is null ? _tarifs : _tarifs.Where(t => t.NomService == service).ToList();
    }

    private void FiltreTarif_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_pret) ChargerTarifs();
    }

    private void Tarif_Selection(object sender, SelectionChangedEventArgs e)
    {
        if (grilleTarifs.SelectedItem is not Tarif t) return;
        cmbTarifService.SelectedItem = (cmbTarifService.ItemsSource as List<Service>)?.FirstOrDefault(s => s.IdService == t.IdService);
        cmbTarifVetement.SelectedItem = (cmbTarifVetement.ItemsSource as List<TypeVetement>)?.FirstOrDefault(v => v.IdTypeVetement == t.IdTypeVetement);
        txtPrix.Text = t.Prix.ToString();
    }

    private bool LireChoixTarif(out Service service, out TypeVetement vetement)
    {
        service = (cmbTarifService.SelectedItem as Service)!;
        vetement = (cmbTarifVetement.SelectedItem as TypeVetement)!;
        if (service is null || vetement is null)
        {
            Ui.Erreur("Choisissez le service et le vêtement.");
            return false;
        }
        return true;
    }

    private void EnregistrerTarif_Click(object sender, RoutedEventArgs e)
    {
        if (!LireChoixTarif(out Service s, out TypeVetement v)) return;
        int? prix = Ui.LireMontant(txtPrix.Text);
        if (prix is null)
        {
            Ui.Erreur("Saisissez le prix en chiffres.");
            return;
        }
        if (Ui.Afficher(AdminService.EnregistrerTarif(v.IdTypeVetement, s.IdService, prix.Value)))
            ChargerTarifs();
    }

    private void SupprimerTarif_Click(object sender, RoutedEventArgs e)
    {
        if (!LireChoixTarif(out Service s, out TypeVetement v)) return;
        if (!Ui.Confirmer($"Ne plus proposer « {v.Libelle} » pour « {s.Nom} » ?")) return;
        if (Ui.Afficher(AdminService.SupprimerTarif(v.IdTypeVetement, s.IdService)))
            ChargerTarifs();
    }

    // ============================ Réglages ============================

    private void EnregistrerParametres_Click(object sender, RoutedEventArgs e)
    {
        grilleParametres.CommitEdit(DataGridEditingUnit.Row, true);
        if (grilleParametres.ItemsSource is List<Parametre> liste && Ui.Afficher(AdminService.EnregistrerParametres(liste)))
            grilleParametres.ItemsSource = AdminService.Parametres();
    }
}
