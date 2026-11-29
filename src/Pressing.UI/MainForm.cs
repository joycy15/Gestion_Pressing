using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class MainForm : Form
{
    private readonly Utilisateur user; private readonly Panel content = new(); private readonly Panel sidebar = new(); private readonly Label title = Ui.Label("Tableau de bord", 20, true); private string currentPage = "dashboard";
    private readonly Dictionary<string, Button> nav = new();

    public MainForm(Utilisateur user)
    {
        this.user = user; Text = $"PressiGest · {user.Nom}"; WindowState = FormWindowState.Maximized; MinimumSize = new Size(1050, 700); BackColor = ThemeManager.Current.Background;
        Build(); ThemeManager.Changed += RefreshTheme;
    }
    private void Build()
    {
        sidebar.Dock = DockStyle.Left; sidebar.Width = 245; sidebar.Padding = new Padding(18, 28, 18, 20); Controls.Add(sidebar);
        var brand = Ui.Label("PressiGest", 24, true); brand.ForeColor = ThemeManager.Current.Accent; brand.Dock = DockStyle.Top; brand.Height = 45; sidebar.Controls.Add(brand);
        var identity = Ui.Label($"{user.Nom}\n{Libelles.De(user.Role)}", 9); identity.Dock = DockStyle.Top; identity.Height = 55; sidebar.Controls.Add(identity);
        var menu = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 260, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 24, 0, 0) }; sidebar.Controls.Add(menu);
        AddNav(menu, "⌂  Tableau de bord", "dashboard");
        if (user.EstAdministrateur) { AddNav(menu, "♙  Utilisateurs", "users"); AddNav(menu, "▦  Services & tarifs", "catalogue"); AddNav(menu, "⚙  Paramètres", "settings"); }
        var logout = Ui.Button("⇥  Se déconnecter"); logout.Dock = DockStyle.Bottom; logout.Click += (_, _) => Close(); sidebar.Controls.Add(logout);
        var header = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(30, 22, 30, 12), BackColor = ThemeManager.Current.Surface }; header.Controls.Add(title);
        var language = Ui.Button("FR / EN"); language.Width = 80; language.Anchor = AnchorStyles.Top | AnchorStyles.Right; language.Click += (_, _) => { Language.Set(!Language.English); ApplyLanguage(); }; language.Location = new Point(Width - 210, 24);
        var themes = new ComboBox { Width = 125, DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Top | AnchorStyles.Right }; themes.Items.AddRange(ThemeManager.Themes.Select(x => x.Name).ToArray()); themes.SelectedIndex = 0; themes.SelectedIndexChanged += (_, _) => ThemeManager.Set(themes.SelectedIndex); themes.Location = new Point(Width - 320, 24); header.Controls.Add(themes); header.Controls.Add(language); header.Resize += (_, _) => { themes.Left = header.ClientSize.Width - 225; language.Left = header.ClientSize.Width - 90; };
        Controls.Add(header); content.Dock = DockStyle.Fill; content.Padding = new Padding(30, 22, 30, 24); Controls.Add(content); ShowPage("dashboard");
    }
    private void AddNav(Control parent, string text, string key) { var b = Ui.Button(text); b.Width = 205; b.Height = 42; b.TextAlign = ContentAlignment.MiddleLeft; b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => ShowPage(key); nav[key] = b; parent.Controls.Add(b); }
    private void ShowPage(string key)
    {
        currentPage = key;
        content.Controls.Clear(); Control page = key switch { "users" => new UsersPanel(), "catalogue" => new CataloguePanel(), "settings" => new SettingsPanel(), _ => new DashboardPanel(user) }; content.Controls.Add(page); title.Text = key switch { "users" => "Utilisateurs", "catalogue" => "Services & tarifs", "settings" => "Paramètres", _ => "Tableau de bord" }; Ui.Theme(this);
    }
    private void ApplyLanguage()
    {
        nav["dashboard"].Text = Language.T("⌂  Tableau de bord", "⌂  Dashboard");
        if (nav.ContainsKey("users")) nav["users"].Text = Language.T("♙  Utilisateurs", "♙  Users");
        if (nav.ContainsKey("catalogue")) nav["catalogue"].Text = Language.T("▦  Services & tarifs", "▦  Services & prices");
        if (nav.ContainsKey("settings")) nav["settings"].Text = Language.T("⚙  Paramètres", "⚙  Settings");
        title.Text = currentPage switch { "users" => Language.T("Utilisateurs", "Users"), "catalogue" => Language.T("Services & tarifs", "Services & prices"), "settings" => Language.T("Paramètres", "Settings"), _ => Language.T("Tableau de bord", "Dashboard") };
        ShowPage(currentPage);
    }
    private void RefreshTheme() { BackColor = ThemeManager.Current.Background; Ui.Theme(this); }
    protected override void OnFormClosed(FormClosedEventArgs e) { Database.IdUtilisateurConnecte = null; base.OnFormClosed(e); }
}

public static class Language
{
    public static bool English { get; private set; }
    public static void Set(bool english) => English = english;
    public static string T(string fr, string en) => English ? en : fr;
}
