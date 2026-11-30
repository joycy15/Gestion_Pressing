using Pressing.BLL;
using Pressing.Models;

namespace Pressing.UI.Forms;

public sealed class AtelierForm : Form
{
    private readonly TabControl _onglets = new();
    private readonly Label _etat = new();
    private readonly Label _indicateurs = new();
    private readonly RoleUtilisateur _roleUtilisateur;
    private readonly Dictionary<string, (DataGridView Grille, Func<List<Commande>> Charger)> _files = new();

    public AtelierForm(RoleUtilisateur roleUtilisateur)
    {
        _roleUtilisateur = roleUtilisateur;
        ConstruireInterface();
    }

    private void ConstruireInterface()
    {
        Text = "PressiGest | Atelier";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1080, 680);
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9F);
        Controls.Clear();

        var entete = new Panel { Dock = DockStyle.Top, Height = 94, BackColor = Color.FromArgb(22, 44, 72), Padding = new Padding(24, 15, 24, 12) };
        var titre = new Label { Text = "ATELIER", ForeColor = Color.White, Font = new Font("Segoe UI", 20F, FontStyle.Bold), AutoSize = true, Location = new Point(24, 14) };
        var sousTitre = new Label { Text = "Suivi des commandes · Lavage, repassage et livraison", ForeColor = Color.FromArgb(197, 211, 229), AutoSize = true, Location = new Point(27, 54) };
        var actualiser = new Button { Text = "Actualiser les files", Width = 150, Height = 36, Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(39, 174, 130), ForeColor = Color.White };
        actualiser.FlatAppearance.BorderSize = 0;
        actualiser.Click += (_, _) => ActualiserToutesLesFiles();
        entete.Resize += (_, _) => actualiser.Location = new Point(entete.ClientSize.Width - actualiser.Width - 24, 26);
        entete.Controls.AddRange([titre, sousTitre, actualiser]);

        _indicateurs.Dock = DockStyle.Top;
        _indicateurs.Height = 42;
        _indicateurs.Padding = new Padding(22, 10, 0, 0);
        _indicateurs.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _indicateurs.ForeColor = Color.FromArgb(47, 70, 96);
        _onglets.Dock = DockStyle.Fill;
        _onglets.Padding = new Point(18, 8);
        if (_roleUtilisateur is RoleUtilisateur.Administrateur or RoleUtilisateur.Laveur)
            AjouterFile("Lavage", AtelierService.FileLavage);
        if (_roleUtilisateur is RoleUtilisateur.Administrateur or RoleUtilisateur.Repasseur)
            AjouterFile("Repassage", AtelierService.FileRepassage);
        if (_roleUtilisateur is RoleUtilisateur.Administrateur or RoleUtilisateur.Livreur)
            AjouterFile("Livraisons", AtelierService.FileLivraison);
        if (_roleUtilisateur == RoleUtilisateur.Administrateur)
            AjouterFile("Toutes les commandes", () => AtelierService.Rechercher(""));

        _etat.Dock = DockStyle.Bottom;
        _etat.Height = 34;
        _etat.Padding = new Padding(20, 8, 0, 0);
        _etat.ForeColor = Color.FromArgb(85, 98, 115);
        _etat.Text = "Prêt · Double-clique sur une commande pour consulter son historique.";

        Controls.Add(_onglets);
        Controls.Add(_etat);
        Controls.Add(_onglets);
        Controls.Add(_indicateurs);
        Controls.Add(entete);
        ActualiserToutesLesFiles();
    }

    private void AjouterFile(string nom, Func<List<Commande>> charger)
    {
        var page = new TabPage(nom) { BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(14) };
        var grille = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 40,
            RowTemplate = { Height = 36 }
        };
        grille.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(232, 238, 245), ForeColor = Color.FromArgb(40, 55, 75), Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        grille.DefaultCellStyle = new DataGridViewCellStyle { SelectionBackColor = Color.FromArgb(218, 235, 248), SelectionForeColor = Color.FromArgb(22, 44, 72) };
        grille.Columns.Add(Texte("NumeroTicket", "Ticket", 1.1F));
        grille.Columns.Add(Texte("NomClient", "Client", 1.4F));
        grille.Columns.Add(Texte("TelephoneClient", "Téléphone", 1.1F));
        grille.Columns.Add(Texte("NomService", "Service", 1.3F));
        grille.Columns.Add(Texte("StatutAffiche", "Statut", 1.0F));
        grille.Columns.Add(Texte("PrioriteAffichee", "Priorité", .75F));
        grille.Columns.Add(Texte("DepotAffiche", "Déposé le", 1.0F));
        grille.Columns.Add(Texte("EcheanceAffichee", "Échéance", 1.0F));
        grille.Columns.Add(Texte("UrgenceAffichee", "Délai", .85F));
        grille.Columns.Add(Texte("VetementsAffiches", "Vêtements", 2.0F));
        grille.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && grille.Rows[e.RowIndex].DataBoundItem is LigneAtelier ligne)
                AfficherHistorique(ligne.Source);
        };
        grille.RowPrePaint += (_, e) =>
        {
            if (e.RowIndex >= 0 && grille.Rows[e.RowIndex].DataBoundItem is LigneAtelier ligne && ligne.EstEnRetard)
                grille.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 239, 235);
        };

        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 10, 0, 0), WrapContents = false };
        if (nom == "Lavage")
            AjouterBouton(actions, "Démarrer le lavage", (_, _) => ExecuterAction(nom, grille, "principal"));
        if (nom == "Repassage")
            AjouterBouton(actions, "Marquer prête", (_, _) => ExecuterAction(nom, grille, "principal"));
        if (nom == "Livraisons")
            AjouterBouton(actions, "Partir en livraison", (_, _) => ExecuterAction(nom, grille, "principal"));
        if (nom == "Lavage")
            AjouterBouton(actions, "Terminer le lavage", (_, _) => ExecuterAction(nom, grille, "terminer"));
        if (nom == "Livraisons")
        {
            AjouterBouton(actions, "Confirmer livrée", (_, _) => ExecuterAction(nom, grille, "livrer"));
            AjouterBouton(actions, "Échec · retour au pressing", (_, _) => ExecuterAction(nom, grille, "echec"));
        }

        var annuler = new Button { Text = "Annuler la commande", AutoSize = true, Height = 34, Margin = new Padding(8, 0, 0, 0), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(255, 242, 242), ForeColor = Color.FromArgb(166, 45, 45), Padding = new Padding(10, 0, 10, 0), Visible = _roleUtilisateur == RoleUtilisateur.Administrateur };
        annuler.FlatAppearance.BorderColor = Color.FromArgb(230, 190, 190);
        annuler.Click += (_, _) => AnnulerCommande(grille);
        actions.Controls.Add(annuler);
        if (nom == "Toutes les commandes")
        {
            var recherche = new TextBox { PlaceholderText = "Ticket, nom ou téléphone...", Width = 330, Height = 32, Font = new Font("Segoe UI", 10F), Margin = new Padding(0, 6, 10, 0) };
            var boutonRecherche = new Button { Text = "Rechercher", Width = 110, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Color.FromArgb(22, 44, 72), Margin = new Padding(0, 5, 0, 0) };
            var barreRecherche = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            boutonRecherche.Click += (_, _) => ActualiserToutesLesFiles();
            recherche.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ActualiserToutesLesFiles();
                }
            };
            barreRecherche.Controls.Add(recherche);
            barreRecherche.Controls.Add(boutonRecherche);
            charger = () => AtelierService.Rechercher(recherche.Text);
            page.Controls.Add(barreRecherche);
        }
        page.Controls.Add(grille);
        page.Controls.Add(actions);
        _onglets.TabPages.Add(page);
        _files[nom] = (grille, charger);
    }

    private static DataGridViewTextBoxColumn Texte(string propriete, string titre, float poids) =>
        new() { DataPropertyName = propriete, HeaderText = titre, FillWeight = poids, MinimumWidth = 70, SortMode = DataGridViewColumnSortMode.Automatic };

    private static void AjouterBouton(FlowLayoutPanel parent, string texte, EventHandler action)
    {
        var bouton = new Button { Text = texte, AutoSize = true, Height = 34, Margin = new Padding(0, 0, 8, 0), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Color.FromArgb(22, 44, 72), Padding = new Padding(10, 0, 10, 0) };
        bouton.FlatAppearance.BorderColor = Color.FromArgb(202, 214, 228);
        bouton.Click += action;
        parent.Controls.Add(bouton);
    }

    private void ActualiserToutesLesFiles()
    {
        try
        {
            var commandesToutesFiles = new List<Commande>();
            foreach (var (grille, charger) in _files.Values)
            {
                var commandes = charger();
                commandesToutesFiles.AddRange(commandes);
                grille.DataSource = null;
                grille.DataSource = commandes.Select(c => new LigneAtelier(c)).ToList();
            }
            var uniques = commandesToutesFiles.GroupBy(c => c.IdCommande).Select(g => g.First()).ToList();
            var actives = uniques.Where(c => c.Statut is not (StatutCommande.Retiree or StatutCommande.Livree or StatutCommande.Vendue or StatutCommande.Annulee)).ToList();
            _indicateurs.Text = $"EN FILE  {actives.Count}     EXPRESS  {uniques.Count(c => c.Prioritaire)}     EN RETARD  {actives.Count(c => c.DateRetraitPrevue < DateTime.Now)}";
            _etat.Text = $"Mise à jour {DateTime.Now:HH:mm} · Express prioritaire · Double-clique pour ouvrir la traçabilité.";
        }
        catch (Exception ex)
        {
            _etat.Text = "Connexion à la base indisponible.";
            MessageBox.Show(this, ex.Message, "Impossible de charger les files", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExecuterAction(string file, DataGridView grille, string action)
    {
        if (grille.CurrentRow?.DataBoundItem is not LigneAtelier ligne)
        {
            MessageBox.Show(this, "Sélectionne d’abord une commande.", "Atelier", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Commande c = ligne.Source;
        string description;
        try
        {
            bool modifie = true;
            if (file == "Lavage" && action == "principal" && c.Statut == StatutCommande.Deposee)
            {
                description = "démarrer le lavage";
                modifie = AtelierService.ChangerStatut(c.IdCommande, StatutCommande.EnLavage, _roleUtilisateur);
            }
            else if (file == "Lavage" && action == "terminer" && c.Statut == StatutCommande.EnLavage)
            {
                description = "terminer le lavage";
                modifie = AtelierService.ChangerStatut(c.IdCommande, StatutCommande.EnRepassage, _roleUtilisateur);
            }
            else if (file == "Repassage" && action == "principal" && c.Statut == StatutCommande.EnRepassage)
            {
                description = "marquer la commande prête";
                modifie = AtelierService.ChangerStatut(c.IdCommande, StatutCommande.Prete, _roleUtilisateur);
            }
            else if (file == "Livraisons" && action == "principal" && c.Statut is StatutCommande.Prete or StatutCommande.Avertie)
            {
                description = "déclarer le départ en livraison";
                modifie = AtelierService.ChangerStatut(c.IdCommande, StatutCommande.EnLivraison, _roleUtilisateur);
            }
            else if (file == "Livraisons" && action == "livrer" && c.Statut == StatutCommande.EnLivraison)
            {
                description = "confirmer la livraison";
                description = "confirmer la livraison";
                AtelierService.ConfirmerLivraison(c.IdCommande, _roleUtilisateur);
            }
            else if (file == "Livraisons" && action == "echec" && c.Statut == StatutCommande.EnLivraison)
            {
                description = "signaler l’échec de livraison";
                modifie = AtelierService.ChangerStatut(c.IdCommande, StatutCommande.Prete, _roleUtilisateur);
            }
            else
            {
                MessageBox.Show(this, "Cette action ne correspond pas au statut actuel de la commande.", "Action indisponible", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!modifie)
                MessageBox.Show(this, "La commande n’a pas pu être mise à jour.", "Aucune modification", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                _etat.Text = $"Commande {c.NumeroTicket} : {description}.";
            ActualiserToutesLesFiles();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Transition refusée", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void AnnulerCommande(DataGridView grille)
    {
        if (_roleUtilisateur != RoleUtilisateur.Administrateur)
        {
            MessageBox.Show(this, "Seul l’administrateur peut annuler une commande.", "Accès refusé", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (grille.CurrentRow?.DataBoundItem is not LigneAtelier ligne)
        {
            MessageBox.Show(this, "Sélectionne d’abord une commande.", "Atelier", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Commande commande = ligne.Source;
        if (commande.Statut is StatutCommande.EnLivraison or StatutCommande.Livree or StatutCommande.Retiree or StatutCommande.Vendue or StatutCommande.Annulee)
        {
            MessageBox.Show(this, "Cette commande a déjà quitté l’atelier ou est terminée; elle ne peut plus être annulée.", "Annulation impossible", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show(this, $"Confirmer l’annulation de {commande.NumeroTicket} ?", "Confirmer l’annulation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        try
        {
            if (!AtelierService.Annuler(commande.IdCommande, _roleUtilisateur))
                MessageBox.Show(this, "La commande n’a pas été trouvée.", "Annulation impossible", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                _etat.Text = $"Commande {commande.NumeroTicket} annulée.";
            ActualiserToutesLesFiles();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Annulation refusée", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    private void AfficherHistorique(Commande commande)
    {
        try
        {
            var lignes = AtelierService.Historique(commande.IdCommande);
            string texte = lignes.Count == 0
                ? "Aucun changement de statut enregistré."
                : string.Join(Environment.NewLine, lignes.Select(h =>
                    $"{h.DateChangement:dd/MM/yyyy HH:mm}  {h.AncienStatut?.ToString() ?? "Création"} → {h.NouveauStatut}  ·  {h.NomUtilisateur}"));
            MessageBox.Show(this, texte, $"Historique · {commande.NumeroTicket}", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Historique indisponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed class LigneAtelier(Commande commande)
    {
        public Commande Source { get; } = commande;
        public string NumeroTicket => Source.NumeroTicket;
        public string NomClient => Source.NomClient;
        public string TelephoneClient => Source.TelephoneClient;
        public string NomService => Source.NomService;
        public string StatutAffiche => Libelles.De(Source.Statut);
        public string PrioriteAffichee => Source.Prioritaire ? "Express" : "Normale";
        public string DepotAffiche => Source.DateDepot.ToString("dd/MM HH:mm");
        public string EcheanceAffichee => Source.DateRetraitPrevue.ToString("dd/MM HH:mm");
        public bool EstEnRetard => Source.DateRetraitPrevue < DateTime.Now && Source.Statut is not (StatutCommande.Retiree or StatutCommande.Livree or StatutCommande.Vendue or StatutCommande.Annulee);
        public string UrgenceAffichee => EstEnRetard ? "En retard" : Source.Prioritaire ? "Express" : "A temps";
        public string VetementsAffiches => string.Join(", ", Source.Lignes.Select(l => $"{l.Quantite} × {l.LibelleVetement}"));
    }
}