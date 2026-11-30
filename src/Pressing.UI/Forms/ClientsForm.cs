using Pressing.BLL;
using Pressing.Models;

namespace Pressing.UI.Forms;

public partial class ClientsForm : Form
{
    private readonly TextBox _txtRecherche = new();
    private readonly Button _btnRechercher = new();
    private readonly Button _btnToutAfficher = new();
    private readonly DataGridView _dgvClients = new();

    private readonly TextBox _txtNom = new();
    private readonly TextBox _txtPrenom = new();
    private readonly TextBox _txtTelephone = new();
    private readonly TextBox _txtEmail = new();
    private readonly TextBox _txtAdresse = new();

    private readonly Button _btnNouveau = new();
    private readonly Button _btnEnregistrer = new();
    private readonly Label _lblResteAPayer = new();
    private readonly DataGridView _dgvHistorique = new();

    private int? _idClientCourant;

    public ClientsForm()
    {
        Text = "PressiGest — Gestion des clients (Comptoir)";
        Size = new Size(1120, 720);
        StartPosition = FormStartPosition.CenterScreen;

        ConstruireInterface();
        ChargerClients();
    }

    private void ConstruireInterface()
    {
        var pnlRecherche = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(10) };
        var lblRecherche = new Label { Text = "Recherche (nom, tél, email) :", AutoSize = true, Location = new Point(12, 16) };
        _txtRecherche.Location = new Point(205, 13);
        _txtRecherche.Width = 320;
        _txtRecherche.TextChanged += (_, _) => ChargerClients(_txtRecherche.Text);

        _btnRechercher.Text = "Rechercher";
        _btnRechercher.Location = new Point(535, 12);
        _btnRechercher.Width = 110;
        _btnRechercher.Click += (_, _) => ChargerClients(_txtRecherche.Text);

        _btnToutAfficher.Text = "Tous";
        _btnToutAfficher.Location = new Point(655, 12);
        _btnToutAfficher.Width = 80;
        _btnToutAfficher.Click += (_, _) => { _txtRecherche.Clear(); ChargerClients(); };

        pnlRecherche.Controls.AddRange(new Control[] { lblRecherche, _txtRecherche, _btnRechercher, _btnToutAfficher });

        var splitMain = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 540,
            Padding = new Padding(10, 0, 10, 10)
        };

        ConfigurerGrilleClients(_dgvClients);
        _dgvClients.SelectionChanged += (_, _) => SelectionnerClientDepuisGrille();
        splitMain.Panel1.Controls.Add(_dgvClients);

        var splitDroit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 330
        };

        var grpFiche = new GroupBox { Text = "Fiche client", Dock = DockStyle.Fill, Padding = new Padding(10) };
        AjouterChamp(grpFiche, "Nom *", _txtNom, 28);
        AjouterChamp(grpFiche, "Prénom", _txtPrenom, 64);
        AjouterChamp(grpFiche, "Téléphone *", _txtTelephone, 100);
        AjouterChamp(grpFiche, "Email *", _txtEmail, 136);
        AjouterChamp(grpFiche, "Adresse", _txtAdresse, 172);

        _btnNouveau.Text = "Nouveau";
        _btnNouveau.Location = new Point(130, 218);
        _btnNouveau.Width = 110;
        _btnNouveau.Click += (_, _) => ReinitialiserFormulaire();

        _btnEnregistrer.Text = "Enregistrer";
        _btnEnregistrer.Location = new Point(250, 218);
        _btnEnregistrer.Width = 130;
        _btnEnregistrer.Click += (_, _) => EnregistrerClient();

        _lblResteAPayer.Text = "Reste à payer total : 0 FCFA";
        _lblResteAPayer.Font = new Font(Font, FontStyle.Bold);
        _lblResteAPayer.AutoSize = true;
        _lblResteAPayer.Location = new Point(16, 265);

        grpFiche.Controls.AddRange(new Control[] { _btnNouveau, _btnEnregistrer, _lblResteAPayer });

        var grpHistorique = new GroupBox { Text = "Historique des commandes du client", Dock = DockStyle.Fill, Padding = new Padding(8) };
        ConfigurerGrilleHistorique(_dgvHistorique);
        grpHistorique.Controls.Add(_dgvHistorique);

        splitDroit.Panel1.Controls.Add(grpFiche);
        splitDroit.Panel2.Controls.Add(grpHistorique);
        splitMain.Panel2.Controls.Add(splitDroit);

        Controls.Add(splitMain);
        Controls.Add(pnlRecherche);
    }

    private static void AjouterChamp(Control parent, string libelle, TextBox zoneTexte, int top)
    {
        var lbl = new Label { Text = libelle, AutoSize = true, Location = new Point(16, top + 3) };
        zoneTexte.Location = new Point(130, top);
        zoneTexte.Width = 310;
        parent.Controls.Add(lbl);
        parent.Controls.Add(zoneTexte);
    }

    private static void ConfigurerGrilleClients(DataGridView dgv)
    {
        dgv.Dock = DockStyle.Fill;
        dgv.ReadOnly = true;
        dgv.MultiSelect = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.AutoGenerateColumns = false;
        dgv.AllowUserToAddRows = false;

        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Client.IdClient), HeaderText = "ID", Width = 55 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Client.Nom), HeaderText = "Nom", Width = 130 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Client.Prenom), HeaderText = "Prénom", Width = 120 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Client.Telephone), HeaderText = "Téléphone", Width = 120 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Client.Email), HeaderText = "Email", Width = 180 });
    }

    private static void ConfigurerGrilleHistorique(DataGridView dgv)
    {
        dgv.Dock = DockStyle.Fill;
        dgv.ReadOnly = true;
        dgv.MultiSelect = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.AutoGenerateColumns = false;
        dgv.AllowUserToAddRows = false;

        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Commande.NumeroTicket), HeaderText = "Ticket", Width = 130 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Commande.NomService), HeaderText = "Service", Width = 140 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Commande.Statut), HeaderText = "Statut", Width = 110 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Commande.MontantTotal), HeaderText = "Total (FCFA)", Width = 100 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Commande.MontantPaye), HeaderText = "Payé (FCFA)", Width = 100 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Commande.ResteAPayer), HeaderText = "Reste (FCFA)", Width = 100 });
    }

    private void ChargerClients(string? filtre = null)
    {
        var liste = ClientService.RechercherClients(filtre);
        _dgvClients.DataSource = liste;

        if (liste.Count == 0)
        {
            _dgvHistorique.DataSource = null;
            _lblResteAPayer.Text = "Reste à payer total : 0 FCFA";
        }
    }

    private void SelectionnerClientDepuisGrille()
    {
        if (_dgvClients.CurrentRow?.DataBoundItem is not Client client)
            return;

        _idClientCourant = client.IdClient;
        _txtNom.Text = client.Nom;
        _txtPrenom.Text = client.Prenom ?? string.Empty;
        _txtTelephone.Text = client.Telephone;
        _txtEmail.Text = client.Email;
        _txtAdresse.Text = client.Adresse ?? string.Empty;

        ChargerHistoriqueClient(client.IdClient);
    }

    private void ChargerHistoriqueClient(int idClient)
    {
        try
        {
            var historique = ClientService.ObtenirHistoriqueCommandes(idClient);
            _dgvHistorique.DataSource = historique;

            int resteTotal = ClientService.CalculerResteAPayerTotal(idClient);
            _lblResteAPayer.Text = $"Reste à payer total : {Libelles.Fcfa(resteTotal)}";
        }
        catch
        {
            _dgvHistorique.DataSource = null;
            _lblResteAPayer.Text = "Reste à payer total : indisponible";
        }
    }

    private void ReinitialiserFormulaire()
    {
        _idClientCourant = null;
        _txtNom.Clear();
        _txtPrenom.Clear();
        _txtTelephone.Clear();
        _txtEmail.Clear();
        _txtAdresse.Clear();
        _dgvHistorique.DataSource = null;
        _lblResteAPayer.Text = "Reste à payer total : 0 FCFA";
        _txtNom.Focus();
    }

    private void EnregistrerClient()
    {
        var client = new Client
        {
            IdClient = _idClientCourant ?? 0,
            Nom = _txtNom.Text,
            Prenom = _txtPrenom.Text,
            Telephone = _txtTelephone.Text,
            Email = _txtEmail.Text,
            Adresse = _txtAdresse.Text
        };

        var (succes, message, idEnregistre) = ClientService.EnregistrerClient(client);
        MessageBox.Show(
            message,
            succes ? "Succès" : "Validation",
            MessageBoxButtons.OK,
            succes ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

        if (!succes)
            return;

        ChargerClients(_txtRecherche.Text);
        _idClientCourant = idEnregistre;
        ChargerHistoriqueClient(idEnregistre);
    }
}
