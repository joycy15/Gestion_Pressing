using Pressing.BLL;
using Pressing.Models;

namespace Pressing.UI.Forms;

public sealed class ConnexionForm : Form
{
    private readonly TextBox _login = new() { PlaceholderText = "Identifiant", Width = 300 };
    private readonly TextBox _motDePasse = new() { PlaceholderText = "Mot de passe", Width = 300, UseSystemPasswordChar = true };
    private readonly Label _message = new() { ForeColor = Color.Firebrick, AutoSize = true };
    public Utilisateur? UtilisateurConnecte { get; private set; }

    public ConnexionForm()
    {
        Text = "PressiGest — Connexion";
        ClientSize = new Size(520, 470);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 10F);

        var bande = new Panel { Dock = DockStyle.Top, Height = 135, BackColor = Color.FromArgb(22, 44, 72) };
        bande.Controls.Add(new Label { Text = "PressiGest", Font = new Font("Segoe UI", 26F, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(35, 26) });
        bande.Controls.Add(new Label { Text = "Le pressing, maîtrisé de bout en bout.", ForeColor = Color.FromArgb(197, 211, 229), AutoSize = true, Location = new Point(39, 83) });

        var loginLabel = new Label { Text = "Identifiant", AutoSize = true, Location = new Point(105, 170) };
        _login.Location = new Point(105, 195);
        var passwordLabel = new Label { Text = "Mot de passe", AutoSize = true, Location = new Point(105, 245) };
        _motDePasse.Location = new Point(105, 270);
        var bouton = new Button { Text = "Se connecter", Location = new Point(105, 335), Size = new Size(300, 42), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(39, 174, 130), ForeColor = Color.White };
        bouton.FlatAppearance.BorderSize = 0;
        bouton.Click += (_, _) => SeConnecter();
        _motDePasse.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SeConnecter(); } };
        _message.Location = new Point(105, 390);
        Controls.AddRange([bande, loginLabel, _login, passwordLabel, _motDePasse, bouton, _message]);
        AcceptButton = bouton;
    }

    private void SeConnecter()
    {
        _message.Text = "";
        try
        {
            var utilisateur = AuthentificationService.Authentifier(_login.Text, _motDePasse.Text);
            if (utilisateur is null)
            {
                _message.Text = "Identifiant/mot de passe invalide ou compte désactivé.";
                _motDePasse.Clear();
                _motDePasse.Focus();
                return;
            }
            UtilisateurConnecte = utilisateur;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch
        {
            _message.Text = "Base indisponible. Vérifiez PostgreSQL et appsettings.json.";
        }
    }
}
