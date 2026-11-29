using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class ModernMainForm : Form
{
    private readonly Utilisateur user; private readonly Panel content = new(); private readonly Label pageTitle = new(); private readonly Dictionary<string, Button> menu = new(); private string current = "dashboard";
    public ModernMainForm(Utilisateur user) { this.user = user; Text = $"PressiGest - {user.Nom}"; WindowState = FormWindowState.Maximized; MinimumSize = new Size(1200, 720); Build(); ThemeManager.Changed += RebuildTheme; ShowPage("dashboard"); FormClosed += (_, _) => ThemeManager.Changed -= RebuildTheme; }
    private void Build()
    {
        var side = new Panel { Dock = DockStyle.Left, Width = 242, BackColor = ThemeManager.Current.Sidebar, Padding = new Padding(20, 22, 14, 16) }; Controls.Add(side); var logo = new Label { Text = "⌂", TextAlign = ContentAlignment.MiddleCenter, Size = new Size(38, 38), BackColor = ThemeManager.Current.Accent, ForeColor = ThemeManager.Current.Sidebar, Font = new Font("Segoe UI", 17, FontStyle.Bold) }; side.Controls.Add(logo); side.Controls.Add(new Label { Text = "PressiGest\nAgence principale", AutoSize = true, ForeColor = ThemeManager.Current.OnSidebar, Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(56, 23) });
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, Top = 70, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 30, 0, 0), BackColor = ThemeManager.Current.Sidebar }; side.Controls.Add(flow); AddSection(flow, "COMPTOIR"); AddItem(flow, "dashboard", "⌂  Tableau de bord"); if (user.Role is RoleUtilisateur.Caissier or RoleUtilisateur.Administrateur) { AddItem(flow, "depot", "⊕  Nouveau depot"); AddItem(flow, "commandes", "☷  Commandes"); AddItem(flow, "retrait", "▢  Retrait"); AddItem(flow, "clients", "♧  Clients"); } if (user.Role is RoleUtilisateur.Laveur or RoleUtilisateur.Administrateur) { AddSection(flow, "ATELIER"); AddItem(flow, "lavage", "◌  Lavage"); } if (user.Role is RoleUtilisateur.Repasseur or RoleUtilisateur.Administrateur) AddItem(flow, "repassage", "▱  Repassage"); if (user.PeutLivrer) { AddSection(flow, "LIVRAISON"); AddItem(flow, "livraisons", "▣  Livraisons"); } if (user.EstAdministrateur) { AddSection(flow, "GERANT"); AddItem(flow, "notifications", "♧  Notifications et emails"); AddItem(flow, "ventes", "◇  Ventes"); AddItem(flow, "settings", "☷  Parametres"); } var logout = Ui.Button("⇥  Se deconnecter"); logout.Width = 205; logout.BackColor = Color.Transparent; logout.ForeColor = ThemeManager.Current.OnSidebar; logout.FlatAppearance.BorderSize = 0; logout.Click += (_, _) => Close(); side.Controls.Add(logout); logout.Dock = DockStyle.Bottom;
        var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = ThemeManager.Current.Background, Padding = new Padding(30, 18, 28, 10) }; pageTitle.Font = new Font("Segoe UI", 26, FontStyle.Bold); pageTitle.ForeColor = ThemeManager.Current.Text; pageTitle.AutoSize = true; header.Controls.Add(pageTitle);
        var search = new TextBox { Width = 280, Height = 36, PlaceholderText = Language.T("Ticket, nom ou téléphone...", "Ticket, name or phone..."), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(Width - 500, 20) }; header.Controls.Add(search);
        var theme = Ui.Button(Language.T("Thème", "Theme")); theme.Anchor = AnchorStyles.Top | AnchorStyles.Right; theme.Location = new Point(Width - 210, 20); theme.Click += (_, _) => ThemeManager.Set((Array.IndexOf(ThemeManager.Themes, ThemeManager.Current) + 1) % ThemeManager.Themes.Length); header.Controls.Add(theme);
        var lang = Ui.Button("FR / EN"); lang.Anchor = AnchorStyles.Top | AnchorStyles.Right; lang.Location = new Point(Width - 125, 20); lang.Click += (_, _) => { Language.Set(!Language.English); RebuildLanguage(); }; header.Controls.Add(lang);
        header.Resize += (_, _) => { search.Left = header.ClientSize.Width - 500; theme.Left = header.ClientSize.Width - 210; lang.Left = header.ClientSize.Width - 125; };
        Controls.Add(header); content.Dock = DockStyle.Fill; content.Padding = new Padding(30, 0, 30, 24); Controls.Add(content);
        
    }
    private void AddSection(Control parent, string text) { parent.Controls.Add(new Label { Text = text, AutoSize = true, ForeColor = ThemeManager.Current.SidebarMuted, Font = new Font("Segoe UI", 8, FontStyle.Bold), Margin = new Padding(12, 10, 0, 5) }); }
    private void AddItem(Control parent, string key, string text) { var b = Ui.Button(text); b.Width = 205; b.Height = 40; b.TextAlign = ContentAlignment.MiddleLeft; b.BackColor = Color.Transparent; b.ForeColor = ThemeManager.Current.SidebarMuted; b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => ShowPage(key); menu[key] = b; parent.Controls.Add(b); }
    private void ShowPage(string key) { current = key; content.Controls.Clear(); pageTitle.Text = key switch { "depot" => Language.T("Nouveau dépôt", "New order"), "commandes" => Language.T("Commandes", "Orders"), "retrait" => Language.T("Retrait", "Pickup"), "clients" => Language.T("Clients", "Customers"), "settings" => Language.T("Paramètres", "Settings"), "lavage" => Language.T("Lavage", "Washing"), "repassage" => Language.T("Repassage", "Ironing"), "livraisons" => Language.T("Livraisons", "Deliveries"), "notifications" => Language.T("Notifications et emails", "Notifications and emails"), "ventes" => Language.T("Ventes", "Sales"), _ => Language.T("Tableau de bord", "Dashboard") }; Control page = key switch { "dashboard" => new MaquetteDashboardPanel(user), "settings" => new AdminSettingsPanel(), "users" => new UsersPanel(), "catalogue" => new CataloguePanel(), _ => new RolePlaceholderPanel(pageTitle.Text) }; content.Controls.Add(page); }
    private void RebuildLanguage()
    {
        if (menu.ContainsKey("dashboard")) menu["dashboard"].Text = Language.T("⌂  Tableau de bord", "⌂  Dashboard");
        if (menu.ContainsKey("depot")) menu["depot"].Text = Language.T("⊕  Nouveau depot", "⊕  New order");
        if (menu.ContainsKey("commandes")) menu["commandes"].Text = Language.T("☷  Commandes", "☷  Orders");
        if (menu.ContainsKey("retrait")) menu["retrait"].Text = Language.T("▢  Retrait", "▢  Pickup");
        if (menu.ContainsKey("clients")) menu["clients"].Text = Language.T("♧  Clients", "♧  Customers");
        if (menu.ContainsKey("lavage")) menu["lavage"].Text = Language.T("◌  Lavage", "◌  Washing");
        if (menu.ContainsKey("repassage")) menu["repassage"].Text = Language.T("▱  Repassage", "▱  Ironing");
        if (menu.ContainsKey("livraisons")) menu["livraisons"].Text = Language.T("▣  Livraisons", "▣  Deliveries");
        if (menu.ContainsKey("settings")) menu["settings"].Text = Language.T("☷  Parametres", "☷  Settings");
        TraduireShell(this);
        ShowPage(current);
    }
    private static void TraduireShell(Control parent)
    {
        var traductions = new Dictionary<string, string> { ["COMPTOIR"] = Language.T("COMPTOIR", "COUNTER"), ["ATELIER"] = Language.T("ATELIER", "WORKSHOP"), ["LIVRAISON"] = Language.T("LIVRAISON", "DELIVERY"), ["GERANT"] = Language.T("GERANT", "MANAGEMENT"), ["Theme"] = Language.T("Theme", "Theme"), ["Thème"] = Language.T("Thème", "Theme"), ["Ticket, nom ou téléphone..."] = Language.T("Ticket, nom ou téléphone...", "Ticket, name or phone..."), ["Ticket, name or phone..."] = Language.T("Ticket, nom ou téléphone...", "Ticket, name or phone...") };
        foreach (Control child in parent.Controls)
        {
            if (traductions.TryGetValue(child.Text, out var texte)) child.Text = texte;
            if (child is TextBox textBox && traductions.TryGetValue(textBox.PlaceholderText, out var placeholder)) textBox.PlaceholderText = placeholder;
            TraduireShell(child);
        }
    }
    private void RebuildTheme() { var page = current; Controls.Clear(); menu.Clear(); Build(); ShowPage(page); }
}
