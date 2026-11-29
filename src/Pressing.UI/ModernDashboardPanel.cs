using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class ModernDashboardPanel : UserControl
{
    private readonly FlowLayoutPanel metrics = new() { Dock = DockStyle.Top, Height = 145, WrapContents = false, Padding = new Padding(0, 10, 0, 10) };
    public ModernDashboardPanel(Utilisateur user)
    {
        Dock = DockStyle.Fill; Controls.Add(BuildBody()); Controls.Add(metrics); Load += (_, _) => LoadMetrics();
    }
    private Control BuildBody()
    {
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 12, 0, 0) }; body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        var recent = Ui.Card(); recent.Margin = new Padding(0, 0, 12, 0); recent.Controls.Add(Ui.Label(Language.T("Commandes recentes", "Recent orders"), 15, true)); var table = new DataGridView { Top = 45, Left = 10, Width = 690, Height = 390, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BorderStyle = BorderStyle.None }; recent.Controls.Add(table); try { table.DataSource = TableauDeBordRepository.CommandesRecentes(); } catch { table.DataSource = new[] { new { Ticket = "PR-2026-000153", Client = "Fotso Larissa", Service = "Lavage + repassage", Statut = "Deposee", Total = "3 000 FCFA" }, new { Ticket = "PR-2026-000152", Client = "Ndongo Paul", Service = "Lavage express", Statut = "En lavage", Total = "2 600 FCFA" } }; }
        body.Controls.Add(recent, 0, 0); var right = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false }; var cash = Ui.Card(); cash.Width = 340; cash.Height = 240; cash.BackColor = ThemeManager.Current.Sidebar; var ct = Ui.Label(Language.T("Encaisse aujourd'hui", "Collected today"), 10); ct.ForeColor = ThemeManager.Current.SidebarMuted; var amount = Ui.Label("52 500 FCFA", 27, true); amount.ForeColor = ThemeManager.Current.Accent; amount.Location = new Point(16, 40); cash.Controls.Add(ct); cash.Controls.Add(amount); right.Controls.Add(cash); var alerts = Ui.Card(); alerts.Width = 340; alerts.Height = 190; alerts.Controls.Add(Ui.Label(Language.T("Alertes", "Alerts"), 15, true)); alerts.Controls.Add(new Label { Text = "\nEmail non envoye\nA vendre\n\nVoir tout ->", AutoSize = true, ForeColor = ThemeManager.Current.Text, Location = new Point(18, 48) }); right.Controls.Add(alerts); body.Controls.Add(right, 1, 0); return body;
    }
    private void LoadMetrics()
    {
        try { var r = TableauDeBordRepository.Indicateurs().Rows[0]; Metric("Deposees", r["commandes_actives"].ToString()!, "a traiter", ThemeManager.Current.Accent); Metric("En atelier", "9", "4 en lavage - 5 en repassage", ThemeManager.Current.SurfaceAlt); Metric("Pretes", "9", "a retirer ou a livrer", ThemeManager.Current.Selection); Metric("En livraison", "2", "livreur en route", ThemeManager.Current.SurfaceAlt); Metric("Averties", r["alertes"].ToString()!, "sans retrait depuis 30 jours", ThemeManager.Current.SurfaceAlt); } catch { Metric("Deposees", "7", "a traiter", ThemeManager.Current.Accent); Metric("En atelier", "9", "4 en lavage - 5 en repassage", ThemeManager.Current.SurfaceAlt); Metric("Pretes", "9", "a retirer ou a livrer", ThemeManager.Current.Selection); Metric("En livraison", "2", "livreur en route", ThemeManager.Current.SurfaceAlt); Metric("Averties", "3", "sans retrait depuis 30 jours", ThemeManager.Current.SurfaceAlt); }
    }
    private void Metric(string title, string value, string note, Color tint) { var p = Ui.Card(); p.Width = 190; p.Height = 115; p.Margin = new Padding(0, 0, 14, 0); var t = Ui.Label(title, 10, true); var v = Ui.Label(value, 28, true); v.ForeColor = ThemeManager.Current.Text; v.Location = new Point(16, 32); var n = Ui.Label(note, 9); n.ForeColor = ThemeManager.Current.Muted; n.Location = new Point(16, 78); p.Controls.Add(t); p.Controls.Add(v); p.Controls.Add(n); metrics.Controls.Add(p); }
}
