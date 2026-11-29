using Pressing.Models;

namespace Pressing.UI.Forms;

public partial class ComptoirForm : Form
{
    private readonly int _idUtilisateurCourant;
    private readonly RoleUtilisateur _roleUtilisateur;

    public ComptoirForm(int idUtilisateurCourant = 1, RoleUtilisateur roleUtilisateur = RoleUtilisateur.Caissier)
    {
        _idUtilisateurCourant = idUtilisateurCourant;
        _roleUtilisateur = roleUtilisateur;

        Text = $"PressiGest — Poste Comptoir ({Libelles.De(_roleUtilisateur)})";
        Size = new Size(640, 320);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        ConstruireInterface();
    }

    private void ConstruireInterface()
    {
        var lblTitre = new Label
        {
            Text = "Accueil Comptoir — Dépôts, Clients & Tickets",
            Font = new Font(Font.FontFamily, 14F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(28, 24)
        };

        var lblSousTitre = new Label
        {
            Text = "Sélectionnez un module pour enregistrer un dépôt ou gérer une fiche client.",
            AutoSize = true,
            Location = new Point(30, 58)
        };

        var btnClients = new Button
        {
            Text = "Gestion des clients",
            Font = new Font(Font, FontStyle.Bold),
            Location = new Point(30, 105),
            Size = new Size(270, 75)
        };
        btnClients.Click += (_, _) =>
        {
            using var form = new ClientsForm();
            form.ShowDialog(this);
        };

        var btnNouveauDepot = new Button
        {
            Text = "Nouveau dépôt & ticket",
            Font = new Font(Font, FontStyle.Bold),
            Location = new Point(325, 105),
            Size = new Size(270, 75)
        };
        btnNouveauDepot.Click += (_, _) =>
        {
            using var form = new NouveauDepotForm(_idUtilisateurCourant);
            form.ShowDialog(this);
        };

        var btnFermer = new Button
        {
            Text = "Fermer",
            Location = new Point(515, 215),
            Size = new Size(80, 32)
        };
        btnFermer.Click += (_, _) => Close();

        Controls.AddRange(new Control[] { lblTitre, lblSousTitre, btnClients, btnNouveauDepot, btnFermer });
    }
}
