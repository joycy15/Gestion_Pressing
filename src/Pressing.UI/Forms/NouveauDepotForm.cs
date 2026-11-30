using Pressing.BLL;
using Pressing.Models;

namespace Pressing.UI.Forms;

public partial class NouveauDepotForm : Form
{
    private readonly int _idUtilisateurCourant;

    private readonly ComboBox _cmbClient = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbService = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbModeRecuperation = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txtAdresseLivraison = new();
    private readonly NumericUpDown _numFraisLivraison = new();
    private readonly Label _lblDateRetraitPrevue = new();

    private readonly ComboBox _cmbTypeVetement = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _numQuantite = new();
    private readonly TextBox _txtObservation = new();
    private readonly Button _btnAjouterLigne = new();
    private readonly Button _btnSupprimerLigne = new();
    private readonly DataGridView _dgvLignes = new();

    private readonly Label _lblTotal = new();
    private readonly Button _btnEnregistrer = new();

    private readonly List<LigneCommande> _lignes = new();

    public NouveauDepotForm(int idUtilisateurCourant = 1)
    {
        _idUtilisateurCourant = idUtilisateurCourant;

        Text = "PressiGest — Nouveau dépôt (Comptoir)";
        Size = new Size(1160, 740);
        StartPosition = FormStartPosition.CenterScreen;

        ConstruireInterface();
        ChargerDonneesInitiales();
        ActualiserCalculs();
    }

    private void ConstruireInterface()
    {
        var grpEntete = new GroupBox
        {
            Text = "Client, service et récupération",
            Location = new Point(12, 12),
            Size = new Size(1120, 155)
        };

        grpEntete.Controls.Add(new Label { Text = "Client * :", AutoSize = true, Location = new Point(16, 30) });
        _cmbClient.Location = new Point(145, 26);
        _cmbClient.Width = 340;
        _cmbClient.SelectedIndexChanged += (_, _) => AppliquerAdresseClientParDefaut();

        grpEntete.Controls.Add(new Label { Text = "Service * :", AutoSize = true, Location = new Point(515, 30) });
        _cmbService.Location = new Point(650, 26);
        _cmbService.Width = 260;
        _cmbService.SelectedIndexChanged += (_, _) => ActualiserCalculs();

        grpEntete.Controls.Add(new Label { Text = "Récupération * :", AutoSize = true, Location = new Point(16, 70) });
        _cmbModeRecuperation.Location = new Point(145, 66);
        _cmbModeRecuperation.Width = 200;
        _cmbModeRecuperation.SelectedIndexChanged += (_, _) => BasculerModeRecuperation();

        grpEntete.Controls.Add(new Label { Text = "Adresse livraison :", AutoSize = true, Location = new Point(365, 70) });
        _txtAdresseLivraison.Location = new Point(490, 66);
        _txtAdresseLivraison.Width = 310;
        _txtAdresseLivraison.TextChanged += (_, _) => ActualiserCalculs();

        grpEntete.Controls.Add(new Label { Text = "Frais (FCFA) :", AutoSize = true, Location = new Point(820, 70) });
        _numFraisLivraison.Location = new Point(925, 66);
        _numFraisLivraison.Width = 140;
        _numFraisLivraison.Maximum = 1_000_000;
        _numFraisLivraison.Increment = 50;
        _numFraisLivraison.ValueChanged += (_, _) => ActualiserCalculs();

        _lblDateRetraitPrevue.Text = "Date retrait prévue : -";
        _lblDateRetraitPrevue.Font = new Font(Font, FontStyle.Bold);
        _lblDateRetraitPrevue.AutoSize = true;
        _lblDateRetraitPrevue.Location = new Point(16, 114);

        grpEntete.Controls.AddRange(new Control[]
        {
            _cmbClient, _cmbService, _cmbModeRecuperation,
            _txtAdresseLivraison, _numFraisLivraison, _lblDateRetraitPrevue
        });

        var grpLignes = new GroupBox
        {
            Text = "Vêtements déposés",
            Location = new Point(12, 180),
            Size = new Size(1120, 430)
        };

        grpLignes.Controls.Add(new Label { Text = "Type * :", AutoSize = true, Location = new Point(16, 32) });
        _cmbTypeVetement.Location = new Point(75, 28);
        _cmbTypeVetement.Width = 240;

        grpLignes.Controls.Add(new Label { Text = "Qté * :", AutoSize = true, Location = new Point(330, 32) });
        _numQuantite.Location = new Point(375, 28);
        _numQuantite.Width = 75;
        _numQuantite.Minimum = 1;
        _numQuantite.Maximum = 500;
        _numQuantite.Value = 1;

        grpLignes.Controls.Add(new Label { Text = "Observation :", AutoSize = true, Location = new Point(465, 32) });
        _txtObservation.Location = new Point(555, 28);
        _txtObservation.Width = 260;

        _btnAjouterLigne.Text = "Ajouter ligne";
        _btnAjouterLigne.Location = new Point(830, 27);
        _btnAjouterLigne.Width = 130;
        _btnAjouterLigne.Click += (_, _) => AjouterLigne();

        _btnSupprimerLigne.Text = "Retirer ligne";
        _btnSupprimerLigne.Location = new Point(970, 27);
        _btnSupprimerLigne.Width = 130;
        _btnSupprimerLigne.Click += (_, _) => SupprimerLigneSelectionnee();

        ConfigurerGrilleLignes(_dgvLignes);
        _dgvLignes.Location = new Point(16, 68);
        _dgvLignes.Size = new Size(1085, 342);

        grpLignes.Controls.AddRange(new Control[]
        {
            _cmbTypeVetement, _numQuantite, _txtObservation,
            _btnAjouterLigne, _btnSupprimerLigne, _dgvLignes
        });

        var pnlBas = new Panel { Location = new Point(12, 622), Size = new Size(1120, 60) };
        _lblTotal.Text = "Montant total : 0 FCFA";
        _lblTotal.Font = new Font(Font.FontFamily, 13F, FontStyle.Bold);
        _lblTotal.AutoSize = true;
        _lblTotal.Location = new Point(12, 16);

        _btnEnregistrer.Text = "Enregistrer le dépôt";
        _btnEnregistrer.Font = new Font(Font, FontStyle.Bold);
        _btnEnregistrer.Location = new Point(920, 10);
        _btnEnregistrer.Width = 190;
        _btnEnregistrer.Height = 38;
        _btnEnregistrer.Click += (_, _) => EnregistrerDepot();

        pnlBas.Controls.AddRange(new Control[] { _lblTotal, _btnEnregistrer });

        Controls.AddRange(new Control[] { grpEntete, grpLignes, pnlBas });
    }

    private static void ConfigurerGrilleLignes(DataGridView dgv)
    {
        dgv.ReadOnly = true;
        dgv.MultiSelect = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.AutoGenerateColumns = false;
        dgv.AllowUserToAddRows = false;

        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(LigneCommande.LibelleVetement), HeaderText = "Vêtement", Width = 280 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(LigneCommande.Quantite), HeaderText = "Quantité", Width = 100 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(LigneCommande.PrixUnitaire), HeaderText = "Prix unitaire (FCFA)", Width = 160 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(LigneCommande.SousTotal), HeaderText = "Sous-total (FCFA)", Width = 160 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(LigneCommande.Observation), HeaderText = "Observation", Width = 360 });
    }

    private void ChargerDonneesInitiales()
    {
        _cmbClient.DataSource = ClientService.ListerClients();
        _cmbService.DataSource = DepotService.ListerServicesActifs();
        _cmbTypeVetement.DataSource = DepotService.ListerTypesVetementActifs();

        _cmbModeRecuperation.DataSource = Enum.GetValues<ModeRecuperation>();
        _cmbModeRecuperation.SelectedItem = ModeRecuperation.Retrait;

        _numFraisLivraison.Value = DepotService.ObtenirFraisLivraisonParDefaut();
        BasculerModeRecuperation();
    }

    private void AppliquerAdresseClientParDefaut()
    {
        if (_cmbClient.SelectedItem is not Client client)
            return;

        if (_cmbModeRecuperation.SelectedItem is ModeRecuperation.Livraison && string.IsNullOrWhiteSpace(_txtAdresseLivraison.Text))
            _txtAdresseLivraison.Text = client.Adresse ?? string.Empty;
    }

    private void BasculerModeRecuperation()
    {
        bool estLivraison = _cmbModeRecuperation.SelectedItem is ModeRecuperation.Livraison;
        _txtAdresseLivraison.Enabled = estLivraison;
        _numFraisLivraison.Enabled = estLivraison;

        if (estLivraison)
        {
            if (_numFraisLivraison.Value <= 0)
                _numFraisLivraison.Value = DepotService.ObtenirFraisLivraisonParDefaut();

            AppliquerAdresseClientParDefaut();
        }
        else
        {
            _txtAdresseLivraison.Clear();
            _numFraisLivraison.Value = 0;
        }

        ActualiserCalculs();
    }

    private void AjouterLigne()
    {
        if (_cmbTypeVetement.SelectedItem is not TypeVetement typeVetement)
        {
            MessageBox.Show("Sélectionnez un type de vêtement.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_cmbService.SelectedItem is not Service service)
        {
            MessageBox.Show("Sélectionnez un service.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var ligne = DepotService.ConstruireLigne(
                typeVetement,
                service,
                (int)_numQuantite.Value,
                _txtObservation.Text);

            _lignes.Add(ligne);
            _txtObservation.Clear();
            _numQuantite.Value = 1;
            RafraichirLignes();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Tarif / Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SupprimerLigneSelectionnee()
    {
        if (_dgvLignes.CurrentRow?.DataBoundItem is not LigneCommande ligne)
            return;

        _lignes.Remove(ligne);
        RafraichirLignes();
    }

    private void RafraichirLignes()
    {
        _dgvLignes.DataSource = null;
        _dgvLignes.DataSource = _lignes.ToList();
        ActualiserCalculs();
    }

    private void ActualiserCalculs()
    {
        ModeRecuperation mode = _cmbModeRecuperation.SelectedItem is ModeRecuperation m
            ? m
            : ModeRecuperation.Retrait;

        int frais = mode == ModeRecuperation.Livraison ? (int)_numFraisLivraison.Value : 0;
        int total = DepotService.CalculerTotalDepot(_lignes, mode, frais);
        _lblTotal.Text = $"Montant total : {Libelles.Fcfa(total)}";

        if (_cmbService.SelectedItem is Service service)
        {
            DateTime datePrevue = DepotService.CalculerDateRetraitPrevue(service);
            _lblDateRetraitPrevue.Text = $"Date retrait prévue : {datePrevue:dd/MM/yyyy HH:mm}";
        }
        else
        {
            _lblDateRetraitPrevue.Text = "Date retrait prévue : -";
        }
    }

    private void EnregistrerDepot()
    {
        var client = _cmbClient.SelectedItem as Client;
        var service = _cmbService.SelectedItem as Service;
        ModeRecuperation mode = _cmbModeRecuperation.SelectedItem is ModeRecuperation m
            ? m
            : ModeRecuperation.Retrait;
        int? frais = mode == ModeRecuperation.Livraison ? (int)_numFraisLivraison.Value : 0;

        var (succes, message, numeroTicket) = DepotService.EnregistrerDepot(
            client,
            service,
            _idUtilisateurCourant,
            mode,
            _txtAdresseLivraison.Text,
            frais,
            _lignes);

        MessageBox.Show(
            message,
            succes ? "Dépôt enregistré" : "Validation",
            MessageBoxButtons.OK,
            succes ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

        if (!succes || string.IsNullOrWhiteSpace(numeroTicket))
            return;

        _lignes.Clear();
        RafraichirLignes();
        _txtAdresseLivraison.Clear();
        _cmbModeRecuperation.SelectedItem = ModeRecuperation.Retrait;
        BasculerModeRecuperation();
    }
}
