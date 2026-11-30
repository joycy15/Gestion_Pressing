using Pressing.Models;

namespace Pressing.UI.Forms;

public sealed class ComptoirForm : Form
{
    private readonly Utilisateur _utilisateur;

    public ComptoirForm(Utilisateur utilisateur)
    {
        _utilisateur = utilisateur;
        Text = $"PressiGest — Espace {Libelles.De(utilisateur.Role)}";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(850, 600);
        Size = new Size(1000, 680);
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 10F);
        ConstruireInterface();
    }

    private void ConstruireInterface()
    {
        var entete = new Panel { Dock = DockStyle.Top, Height = 132, BackColor = Color.FromArgb(22, 44, 72) };
        entete.Controls.Add(new Label { Text = "PRESSIGEST", ForeColor = Color.White, Font = new Font("Segoe UI", 24F, FontStyle.Bold), AutoSize = true, Location = new Point(32, 23) });
        entete.Controls.Add(new Label { Text = $"Bonjour {_utilisateur.Nom}  ·  {Libelles.De(_utilisateur.Role)}", ForeColor = Color.FromArgb(196, 212, 230), AutoSize = true, Location = new Point(36, 78) });

        var modules = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28), AutoScroll = true, WrapContents = true, BackColor = Color.FromArgb(245, 247, 250) };
        bool comptoirAutorise = _utilisateur.Role is RoleUtilisateur.Caissier or RoleUtilisateur.Administrateur;
        bool atelierAutorise = _utilisateur.Role is RoleUtilisateur.Laveur or RoleUtilisateur.Repasseur or RoleUtilisateur.Administrateur;
        bool livraisonAutorisee = _utilisateur.Role is RoleUtilisateur.Livreur or RoleUtilisateur.Administrateur;

        if (comptoirAutorise)
            modules.Controls.Add(Carte("Comptoir", "Clients, nouveaux dépôts et tickets", "Ouvrir le comptoir", Color.FromArgb(47, 109, 178), () =>
            {
                using var form = new ComptoirActionsForm(_utilisateur.IdUtilisateur);
                form.ShowDialog(this);
            }));

        if (atelierAutorise)
            modules.Controls.Add(Carte("Atelier", "Priorités, lavage, repassage et historique", "Ouvrir l’atelier", Color.FromArgb(39, 174, 130), () =>
            {
                using var form = new AtelierForm(_utilisateur.Role);
                form.ShowDialog(this);
            }));

        if (livraisonAutorisee)
            modules.Controls.Add(Carte("Livraisons", "Tournées, départs et retours", "Ouvrir les livraisons", Color.FromArgb(221, 143, 47), () =>
            {
                using var form = new AtelierForm(_utilisateur.Role);
                form.ShowDialog(this);
            }));

        var pied = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.White, Padding = new Padding(24, 10, 24, 10) };
        var quitter = new Button { Text = "Quitter la session", Dock = DockStyle.Right, Width = 170, FlatStyle = FlatStyle.Flat };
        quitter.Click += (_, _) => Close();
        pied.Controls.Add(quitter);

        Controls.Add(modules);
        Controls.Add(pied);
        Controls.Add(entete);
    }

    private static Control Carte(string titre, string description, string action, Color couleur, Action ouvrir)
    {
        var carte = new Panel { Size = new Size(400, 215), BackColor = Color.White, Margin = new Padding(12), Padding = new Padding(22) };
        var bande = new Panel { Dock = DockStyle.Left, Width = 7, BackColor = couleur };
        var lblTitre = new Label { Text = titre, Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Color.FromArgb(22, 44, 72), AutoSize = true, Location = new Point(28, 28) };
        var lblDescription = new Label { Text = description, Font = new Font("Segoe UI", 10F), ForeColor = Color.FromArgb(91, 105, 121), AutoSize = true, Location = new Point(30, 78) };
        var bouton = new Button { Text = action, Location = new Point(28, 145), Size = new Size(210, 42), FlatStyle = FlatStyle.Flat, BackColor = couleur, ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        bouton.FlatAppearance.BorderSize = 0;
        bouton.Click += (_, _) => ouvrir();
        carte.Controls.AddRange([bande, lblTitre, lblDescription, bouton]);
        return carte;
    }
}

internal sealed class ComptoirActionsForm : Form
{
    private readonly int _idUtilisateur;

    public ComptoirActionsForm(int idUtilisateur)
    {
        _idUtilisateur = idUtilisateur;
        Text = "PressiGest — Comptoir";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(660, 310);
        BackColor = Color.FromArgb(245, 247, 250);

        var titre = new Label { Text = "Comptoir", Font = new Font("Segoe UI", 21F, FontStyle.Bold), AutoSize = true, Location = new Point(28, 22) };
        var clients = new Button { Text = "Gestion des clients", Location = new Point(32, 92), Size = new Size(280, 90), FlatStyle = FlatStyle.Flat, BackColor = Color.White };
        clients.Click += (_, _) => { using var form = new ClientsForm(); form.ShowDialog(this); };
        var depot = new Button { Text = "Nouveau dépôt et ticket", Location = new Point(340, 92), Size = new Size(280, 90), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(39, 174, 130), ForeColor = Color.White };
        depot.Click += (_, _) => { using var form = new NouveauDepotForm(_idUtilisateur); form.ShowDialog(this); };
        Controls.AddRange([titre, clients, depot]);
    }
}
