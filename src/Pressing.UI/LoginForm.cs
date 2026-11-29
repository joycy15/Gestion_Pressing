using Pressing.BLL;
using Pressing.DAL;

namespace Pressing.UI;

public sealed class LoginForm : Form
{
    private readonly TextBox login = new() { PlaceholderText = "Identifiant", Dock = DockStyle.Top, Height = 42 };
    private readonly TextBox password = new() { PlaceholderText = "Mot de passe", UseSystemPasswordChar = true, Dock = DockStyle.Top, Height = 42 };
    private readonly Label error = Ui.Label("", 9);

    public LoginForm()
    {
        Text = "PressiGest · Connexion"; StartPosition = FormStartPosition.CenterScreen; Size = new Size(480, 620); MinimumSize = new Size(420, 560);
        BackColor = ThemeManager.Current.Background; ThemeManager.Changed += ApplyTheme;
        var panel = new Panel { Width = 360, Height = 390, Anchor = AnchorStyles.None, Padding = new Padding(30), BackColor = ThemeManager.Current.Surface };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var brand = Ui.Label("PressiGest", 26, true); brand.ForeColor = ThemeManager.Current.Accent;
        layout.Controls.Add(brand, 0, 0); layout.Controls.Add(Ui.Label("Bienvenue dans votre espace de gestion", 11), 0, 1); layout.Controls.Add(login, 0, 2); layout.Controls.Add(new Panel(), 0, 3); layout.Controls.Add(password, 0, 4); layout.Controls.Add(error, 0, 5);
        var connect = Ui.Button("Se connecter", true); connect.Dock = DockStyle.Fill; connect.Click += Connecter; layout.Controls.Add(connect, 0, 6);
        panel.Controls.Add(layout); Controls.Add(panel);
        var language = Ui.Button("FR / EN"); language.Width = 80; language.Anchor = AnchorStyles.Top | AnchorStyles.Right; language.Location = new Point(ClientSize.Width - 105, 18); language.Click += (_, _) => { Language.Set(!Language.English); ApplyLanguage(); };
        var themes = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Top | AnchorStyles.Left }; themes.Items.AddRange(ThemeManager.Themes.Select(x => x.Name).ToArray()); themes.SelectedIndex = 0; themes.Location = new Point(18, 20); themes.SelectedIndexChanged += (_, _) => ThemeManager.Set(themes.SelectedIndex);
        Controls.Add(language); Controls.Add(themes); panel.Location = new Point((ClientSize.Width - panel.Width) / 2, (ClientSize.Height - panel.Height) / 2); panel.Anchor = AnchorStyles.None;
        AcceptButton = connect; Resize += (_, _) => panel.Location = new Point((ClientSize.Width - panel.Width) / 2, (ClientSize.Height - panel.Height) / 2);
    }

    private void Connecter(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(login.Text) || string.IsNullOrWhiteSpace(password.Text)) { error.Text = "Veuillez remplir les deux champs."; error.ForeColor = Color.IndianRed; return; }
        try
        {
            var user = Authentification.Connexion(login.Text, password.Text);
            if (user is null) { error.Text = "Identifiant ou mot de passe incorrect."; error.ForeColor = Color.IndianRed; return; }
            Hide(); using var main = new MainForm(user); main.ShowDialog(this); Database.IdUtilisateurConnecte = null; Show();
        }
        catch (Exception ex) { error.Text = ErreurBase.Message(ex); error.ForeColor = Color.IndianRed; }
    }
    private void ApplyTheme() { BackColor = ThemeManager.Current.Background; Ui.Theme(this); }
    private void ApplyLanguage()
    {
        Text = Language.T("PressiGest · Connexion", "PressiGest · Sign in");
        login.PlaceholderText = Language.T("Identifiant", "Username"); password.PlaceholderText = Language.T("Mot de passe", "Password");
        if (Controls.OfType<Panel>().FirstOrDefault() is Panel panel && panel.Controls.OfType<TableLayoutPanel>().FirstOrDefault() is TableLayoutPanel layout)
        {
            if (layout.GetControlFromPosition(0, 1) is Label welcome) welcome.Text = Language.T("Bienvenue dans votre espace de gestion", "Welcome to your management space");
            if (layout.GetControlFromPosition(0, 6) is Button connect) connect.Text = Language.T("Se connecter", "Sign in");
        }
    }
}
