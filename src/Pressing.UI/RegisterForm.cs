using Pressing.BLL;
using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class RegisterForm : Form
{
    private readonly TextBox name = new() { PlaceholderText = "Nom complet", Width = 300, Height = 34 };
    private readonly TextBox login = new() { PlaceholderText = "Identifiant", Width = 300, Height = 34 };
    private readonly TextBox password = new() { PlaceholderText = "Mot de passe", UseSystemPasswordChar = true, Width = 300, Height = 34 };
    private readonly ComboBox role = new() { Width = 300, Height = 34, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label error = new() { AutoSize = true, ForeColor = Color.Firebrick };
    public RegisterForm()
    {
        Text = "Creer un compte"; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; ClientSize = new Size(410, 360); BackColor = Color.White;
        role.Items.AddRange(Enum.GetValues<RoleUtilisateur>().Select(x => x == RoleUtilisateur.ServiceEmail ? "Service e-mail" : Libelles.De(x)).ToArray()); role.SelectedIndex = 1;
        var l = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(25), ColumnCount = 1, RowCount = 8 }; l.Controls.Add(new Label { Text = "Nouveau compte", AutoSize = true, Font = new Font("Segoe UI", 20, FontStyle.Bold) }, 0, 0); l.Controls.Add(name, 0, 1); l.Controls.Add(login, 0, 2); l.Controls.Add(password, 0, 3); l.Controls.Add(role, 0, 4); l.Controls.Add(error, 0, 5); var create = Ui.Button("Creer le compte", true); create.Width = 300; create.Click += Creer; l.Controls.Add(create, 0, 6); Controls.Add(l);
    }
    private void Creer(object? sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(login.Text) || password.Text.Length < 4) { error.Text = "Nom, identifiant et mot de passe (4 caracteres minimum) obligatoires."; return; }
            if (UtilisateurRepository.LoginExiste(login.Text)) { error.Text = "Cet identifiant existe deja."; return; }
            var selected = Enum.GetValues<RoleUtilisateur>()[role.SelectedIndex]; var hash = Authentification.CreerMotDePasse(password.Text); UtilisateurRepository.Ajouter(new Utilisateur { Nom = name.Text.Trim(), Login = login.Text.Trim(), MotDePasseHash = hash.Hash, Sel = hash.Sel, Role = selected, Actif = true }); MessageBox.Show("Compte cree et enregistre dans PostgreSQL.", "PressiGest", MessageBoxButtons.OK, MessageBoxIcon.Information); DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { error.Text = ErreurBase.Message(ex); }
    }
}
