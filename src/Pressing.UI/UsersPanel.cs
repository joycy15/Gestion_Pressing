using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class UsersPanel : UserControl
{
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BorderStyle = BorderStyle.None };
    public UsersPanel()
    {
        Dock = DockStyle.Fill; var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, FlowDirection = FlowDirection.LeftToRight }; var add = Ui.Button("+ Nouvel utilisateur", true); var toggle = Ui.Button("Activer / désactiver"); add.Click += (_, _) => Add(); toggle.Click += (_, _) => Toggle(); bar.Controls.Add(add); bar.Controls.Add(toggle); Controls.Add(grid); Controls.Add(bar); Load += (_, _) => RefreshGrid();
    }
    private void RefreshGrid() { try { grid.DataSource = UtilisateurRepository.ListerTous().Select(x => new { x.IdUtilisateur, Nom = x.Nom, Login = x.Login, Rôle = Libelles.De(x.Role), État = x.Actif ? "Actif" : "Désactivé", CrééLe = x.DateCreation.ToString("dd/MM/yyyy") }).ToList(); } catch (Exception ex) { MessageBox.Show(ErreurBase.Message(ex), "Utilisateurs"); } }
    private void Add()
    {
        using var d = new Form { Text = "Nouvel utilisateur", Size = new Size(420, 360), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
        var n = new TextBox { PlaceholderText = "Nom complet", Dock = DockStyle.Top, Height = 38 }; var l = new TextBox { PlaceholderText = "Identifiant", Dock = DockStyle.Top, Height = 38 }; var p = new TextBox { PlaceholderText = "Mot de passe", UseSystemPasswordChar = true, Dock = DockStyle.Top, Height = 38 }; var role = new ComboBox { Dock = DockStyle.Top, Height = 38, DropDownStyle = ComboBoxStyle.DropDownList }; role.Items.AddRange(Enum.GetNames<RoleUtilisateur>()); role.SelectedIndex = 1; var ok = Ui.Button("Créer", true); ok.Dock = DockStyle.Bottom; ok.Click += (_, _) => { try { if (string.IsNullOrWhiteSpace(n.Text) || string.IsNullOrWhiteSpace(l.Text) || string.IsNullOrWhiteSpace(p.Text)) throw new InvalidOperationException("Tous les champs sont obligatoires."); if (UtilisateurRepository.LoginExiste(l.Text)) throw new InvalidOperationException("Cet identifiant est déjà utilisé."); var h = Pressing.BLL.Authentification.CreerMotDePasse(p.Text); UtilisateurRepository.Ajouter(new Utilisateur { Nom = n.Text, Login = l.Text, MotDePasseHash = h.Hash, Sel = h.Sel, Role = Enum.Parse<RoleUtilisateur>(role.Text) }); d.DialogResult = DialogResult.OK; } catch (Exception ex) { MessageBox.Show(ErreurBase.Message(ex)); } }; d.Controls.Add(ok); d.Controls.Add(role); d.Controls.Add(p); d.Controls.Add(l); d.Controls.Add(n); if (d.ShowDialog(FindForm()) == DialogResult.OK) RefreshGrid();
    }
    private void Toggle() { if (grid.CurrentRow?.Cells["IdUtilisateur"].Value is not int id) return; var current = UtilisateurRepository.ListerTous().First(x => x.IdUtilisateur == id); if (current.EstAdministrateur && current.Actif && UtilisateurRepository.CompterAdministrateursActifs() == 1) { MessageBox.Show("Le dernier administrateur actif ne peut pas être désactivé."); return; } current.Actif = !current.Actif; try { UtilisateurRepository.Modifier(current); RefreshGrid(); } catch (Exception ex) { MessageBox.Show(ErreurBase.Message(ex)); } }
}
