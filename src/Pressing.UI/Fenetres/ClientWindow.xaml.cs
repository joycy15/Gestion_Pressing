// =====================================================================
//  ClientWindow.xaml.cs  —  Ajout / modification d'un client
// ---------------------------------------------------------------------
//  Après « Enregistrer », la propriété Client contient le client à jour
//  (avec son IdClient) : l'écran Nouveau dépôt le sélectionne aussitôt.
// =====================================================================

using System.Windows;
using Pressing.BLL;
using Pressing.Models;
using Pressing.UI.Outils;

namespace Pressing.UI.Fenetres;

public partial class ClientWindow : Window
{
    /// <summary>Le client enregistré (rempli après un enregistrement réussi).</summary>
    public Client Client { get; private set; }

    /// <param name="client">null pour un nouveau client ; sinon le client à modifier.</param>
    /// <param name="telephone">Numéro déjà saisi (nouveau client depuis le dépôt).</param>
    public ClientWindow(Client? client = null, string? telephone = null)
    {
        InitializeComponent();
        Client = client ?? new Client { Telephone = telephone ?? string.Empty };

        lblTitre.Text = Client.IdClient == 0 ? "Nouveau client" : "Modifier le client";
        txtNom.Text = Client.Nom;
        txtPrenom.Text = Client.Prenom;
        txtTelephone.Text = Client.Telephone;
        txtEmail.Text = Client.Email;
        txtAdresse.Text = Client.Adresse;
        Loaded += (_, _) => txtNom.Focus();
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        var copie = new Client
        {
            IdClient = Client.IdClient,
            Nom = txtNom.Text,
            Prenom = txtPrenom.Text,
            Telephone = txtTelephone.Text,
            Email = txtEmail.Text,
            Adresse = txtAdresse.Text,
            DateInscription = Client.DateInscription
        };

        var r = ClientService.Enregistrer(copie);
        if (!r.Ok || r.Valeur is null)
        {
            Ui.Erreur(r.Message);
            return;
        }
        Client = r.Valeur;
        DialogResult = true;
    }
}
