using Pressing.BLL;
using Pressing.DAL;

namespace Pressing.UI;

public sealed class ModernLoginForm : Form
{
    private readonly TextBox login = new() { PlaceholderText = "Identifiant", Width = 348, Height = 42, Font = new Font("Segoe UI", 11) };
    private readonly TextBox password = new() { PlaceholderText = "Mot de passe", UseSystemPasswordChar = true, Width = 348, Height = 42, Font = new Font("Segoe UI", 11) };
    private readonly Label error = new() { AutoSize = true, ForeColor = Color.Firebrick };

    public ModernLoginForm()
    {
        Text = "PressiGest - Connexion"; WindowState = FormWindowState.Maximized; MinimumSize = new Size(1100, 680); StartPosition = FormStartPosition.CenterScreen; BackColor = ThemeManager.Current.Background;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 }; root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); root.Controls.Add(Brand(), 0, 0); root.Controls.Add(LoginCard(), 1, 0); Controls.Add(root);
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = ThemeManager.Current.Background }; var theme = Ui.Button(Language.T("Thème", "Theme")); theme.Anchor = AnchorStyles.Top | AnchorStyles.Right; theme.Location = new Point(Width - 205, 8); theme.Click += (_, _) => ThemeManager.Set((Array.IndexOf(ThemeManager.Themes, ThemeManager.Current) + 1) % ThemeManager.Themes.Length); toolbar.Controls.Add(theme); var language = Ui.Button("FR / EN"); language.Anchor = AnchorStyles.Top | AnchorStyles.Right; language.Location = new Point(Width - 115, 8); language.Click += (_, _) => { Language.Set(!Language.English); RebuildLanguage(); }; toolbar.Controls.Add(language); toolbar.Resize += (_, _) => { theme.Left = toolbar.ClientSize.Width - 205; language.Left = toolbar.ClientSize.Width - 115; }; Controls.Add(toolbar); AcceptButton = Controls.OfType<TableLayoutPanel>().First().Controls.OfType<Panel>().Last().Controls.OfType<Button>().FirstOrDefault(); ThemeManager.Changed += RebuildTheme; FormClosed += (_, _) => ThemeManager.Changed -= RebuildTheme;
    }

    private Control Brand()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = ThemeManager.Current.Sidebar, Padding = new Padding(54, 40, 50, 40) }; var logo = new Label { Text = "⌂", TextAlign = ContentAlignment.MiddleCenter, Size = new Size(40, 40), BackColor = ThemeManager.Current.Accent, ForeColor = ThemeManager.Current.Sidebar, Font = new Font("Segoe UI", 18, FontStyle.Bold) }; p.Controls.Add(logo); var name = new Label { Text = "PressiGest", AutoSize = true, ForeColor = ThemeManager.Current.OnSidebar, Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(56, 42) }; p.Controls.Add(name); p.Controls.Add(new Label { Text = "Agence principale", AutoSize = true, ForeColor = ThemeManager.Current.SidebarMuted, Location = new Point(56, 65) }); p.Controls.Add(new Label { Text = "Du depot au retrait\nou a la livraison,\nchaque article suivi.", AutoSize = true, ForeColor = ThemeManager.Current.OnSidebar, Font = new Font("Segoe UI", 35, FontStyle.Bold), Location = new Point(54, 250) }); p.Controls.Add(new Label { Text = "Enregistrez les depots avec leur service, suivez le lavage et le\nrepassage, prevenez le client par email quand sa commande est\nprete et livrez-la s'il le demande.", AutoSize = true, ForeColor = ThemeManager.Current.SidebarMuted, Font = new Font("Segoe UI", 12), Location = new Point(56, 480) }); return p;
    }

    private Control LoginCard()
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = ThemeManager.Current.Background }; var card = new Panel { Size = new Size(410, 560), BackColor = ThemeManager.Current.Surface, Padding = new Padding(30), Anchor = AnchorStyles.None }; host.Controls.Add(card); host.Resize += (_, _) => card.Location = new Point((host.ClientSize.Width - card.Width) / 2, (host.ClientSize.Height - card.Height) / 2);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = ThemeManager.Current.Surface }; flow.Controls.Add(new Label { Text = "Connexion", AutoSize = true, Font = new Font("Segoe UI", 26, FontStyle.Bold), ForeColor = ThemeManager.Current.Text, Margin = new Padding(0, 0, 0, 4) }); flow.Controls.Add(new Label { Text = "Entrez vos identifiants : le menu s'adapte a votre role.", AutoSize = true, ForeColor = ThemeManager.Current.Muted, Margin = new Padding(0, 0, 0, 18) }); AddField(flow, "Identifiant", login); AddField(flow, "Mot de passe", password); flow.Controls.Add(error); var connect = new Button { Text = "Se connecter  ->", Width = 348, Height = 48, BackColor = ThemeManager.Current.Accent, ForeColor = ThemeManager.Current.OnSidebar, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 14, 0, 8) }; connect.Click += Connecter; flow.Controls.Add(connect); var register = Ui.Button("Creer un compte"); register.Width = 348; register.Click += (_, _) => { if (PreparerConnexion()) { using var form = new RegisterForm(); form.ShowDialog(this); } }; flow.Controls.Add(register); flow.Controls.Add(new Label { Text = "Administrateur    tout, y compris comptes, prix\nCaissier              clients, depots, paiements, retraits\nLaveur               file de lavage\nRepasseur          file de repassage\nLivreur              commandes a livrer\nService e-mail      gestion des emails", AutoSize = true, BackColor = ThemeManager.Current.SurfaceAlt, Padding = new Padding(14), ForeColor = ThemeManager.Current.Text }); card.Controls.Add(flow); return host;
    }
    private static void AddField(FlowLayoutPanel flow, string label, TextBox field) { flow.Controls.Add(new Label { Text = label, AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(0, 0, 0, 5) }); flow.Controls.Add(field); }
    private void Connecter(object? sender, EventArgs e)
    {
        error.Text = string.Empty;
        try
        {
            if (string.IsNullOrWhiteSpace(login.Text) || string.IsNullOrWhiteSpace(password.Text)) { error.Text = "Identifiant et mot de passe obligatoires."; return; }
            if (!PreparerConnexion()) return;
            var user = Authentification.Connexion(login.Text.Trim(), password.Text);
            if (user is null) { error.Text = "Identifiant ou mot de passe incorrect."; return; }
            Hide(); using var main = new ModernMainForm(user); main.ShowDialog(this); Database.IdUtilisateurConnecte = null; Show();
        }
        catch (Exception ex) { error.Text = ErreurBase.Message(ex); }
    }

    private bool PreparerConnexion()
    {
        try
        {
            Configuration.DefinirChaineConnexion(DatabaseBootstrapper.ConnexionAutomatique("localhost", 5432, "postgres", "2002"));
            return true;
        }
        catch (Exception ex) { error.Text = ErreurBase.Message(ex); return false; }
    }

    private void RebuildLanguage()
    {
        var traductions = new Dictionary<string, string>
        {
            ["Connexion"] = Language.T("Connexion", "Sign in"),
            ["Sign in"] = Language.T("Connexion", "Sign in"),
            ["Entrez vos identifiants : le menu s'adapte a votre role."] = Language.T("Entrez vos identifiants : le menu s'adapte a votre role.", "Enter your credentials: the menu adapts to your role."),
            ["Enter your credentials: the menu adapts to your role."] = Language.T("Entrez vos identifiants : le menu s'adapte a votre role.", "Enter your credentials: the menu adapts to your role."),
            ["Se connecter  ->"] = Language.T("Se connecter  ->", "Sign in  ->"),
            ["Sign in  ->"] = Language.T("Se connecter  ->", "Sign in  ->"),
            ["Creer un compte"] = Language.T("Creer un compte", "Create account"),
            ["Create account"] = Language.T("Creer un compte", "Create account"),
            ["Thème"] = Language.T("Thème", "Theme"),
            ["Theme"] = Language.T("Thème", "Theme"),
            ["Agence principale"] = Language.T("Agence principale", "Main branch"),
            ["Du depot au retrait\nou a la livraison,\nchaque article suivi."] = Language.T("Du depot au retrait\nou a la livraison,\nchaque article suivi.", "From drop-off to pickup\nor delivery,\nevery item tracked."),
            ["Administrateur    tout, y compris comptes, prix\nCaissier              clients, depots, paiements, retraits\nLaveur               file de lavage\nRepasseur          file de repassage\nLivreur              commandes a livrer\nService e-mail      gestion des emails"] = Language.T("Administrateur    tout, y compris comptes, prix\nCaissier              clients, depots, paiements, retraits\nLaveur               file de lavage\nRepasseur          file de repassage\nLivreur              commandes a livrer\nService e-mail      gestion des emails", "Administrator    everything, including accounts, prices\nCashier              customers, orders, payments, pickups\nWasher              washing queue\nIroner               ironing queue\nDriver               deliveries\nEmail service      email management")
        };
        Traduire(this, traductions);
    }

    private static void Traduire(Control parent, IReadOnlyDictionary<string, string> traductions)
    {
        foreach (Control child in parent.Controls)
        {
            if (traductions.TryGetValue(child.Text, out var texte)) child.Text = texte;
            if (child is TextBox textBox && textBox.PlaceholderText is { Length: > 0 } placeholder && traductions.TryGetValue(placeholder, out var placeholderTraduit)) textBox.PlaceholderText = placeholderTraduit;
            Traduire(child, traductions);
        }
    }

    private void RebuildTheme()
    {
        BackColor = ThemeManager.Current.Background;
        Controls.Clear();
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 }; root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); root.Controls.Add(Brand(), 0, 0); root.Controls.Add(LoginCard(), 1, 0); Controls.Add(root);
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = ThemeManager.Current.Background }; var theme = Ui.Button(Language.T("Thème", "Theme")); theme.Anchor = AnchorStyles.Top | AnchorStyles.Right; theme.Location = new Point(Width - 205, 8); theme.Click += (_, _) => ThemeManager.Set((Array.IndexOf(ThemeManager.Themes, ThemeManager.Current) + 1) % ThemeManager.Themes.Length); toolbar.Controls.Add(theme); var language = Ui.Button("FR / EN"); language.Anchor = AnchorStyles.Top | AnchorStyles.Right; language.Location = new Point(Width - 115, 8); language.Click += (_, _) => { Language.Set(!Language.English); RebuildLanguage(); }; toolbar.Controls.Add(language); toolbar.Resize += (_, _) => { theme.Left = toolbar.ClientSize.Width - 205; language.Left = toolbar.ClientSize.Width - 115; }; Controls.Add(toolbar); AcceptButton = Controls.OfType<TableLayoutPanel>().First().Controls.OfType<Panel>().Last().Controls.OfType<Button>().FirstOrDefault();
    }
}
