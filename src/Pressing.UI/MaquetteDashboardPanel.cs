using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class MaquetteDashboardPanel : UserControl
{
    public MaquetteDashboardPanel(Utilisateur user)
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(0, 4, 0, 0);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 138));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(Metrics(), 0, 0);
        root.Controls.Add(MainContent(), 0, 1);
        Controls.Add(root);
    }

    private Control Metrics()
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Padding = new Padding(0, 8, 0, 8) };
        for (var i = 0; i < 5; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        grid.Controls.Add(Metric(Language.T("Déposées", "Dropped off"), "7", Language.T("à laver", "to wash"), Color.FromArgb(255, 241, 211)), 0, 0);
        grid.Controls.Add(Metric(Language.T("En atelier", "In workshop"), "9", Language.T("4 en lavage · 5 en repassage", "4 washing · 5 ironing"), Color.FromArgb(226, 237, 234)), 1, 0);
        grid.Controls.Add(Metric(Language.T("Prêtes", "Ready"), "9", Language.T("à retirer ou à livrer", "pickup or delivery"), Color.FromArgb(215, 242, 232)), 2, 0);
        grid.Controls.Add(Metric(Language.T("En livraison", "Out for delivery"), "2", Language.T("livreur en route", "driver on the road"), Color.FromArgb(226, 237, 234)), 3, 0);
        grid.Controls.Add(Metric(Language.T("Averties", "Alerts"), "3", Language.T("sans retrait depuis 30 jours", "not picked up for 30 days"), Color.FromArgb(255, 226, 220)), 4, 0);
        return grid;
    }

    private static Control Metric(string title, string value, string note, Color tint)
    {
        var card = Ui.Card(); card.Height = 112; card.Margin = new Padding(0, 0, 12, 0);
        var icon = new Panel { Width = 34, Height = 30, BackColor = tint, Location = new Point(150, 14) };
        var label = Ui.Label(title, 10, true); label.Location = new Point(16, 16);
        var amount = Ui.Label(value, 28, true); amount.Location = new Point(16, 40);
        var detail = Ui.Label(note, 8); detail.ForeColor = ThemeManager.Current.Muted; detail.Location = new Point(16, 86);
        card.Controls.AddRange([label, amount, detail, icon]); return card;
    }

    private Control MainContent()
    {
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        body.Controls.Add(Orders(), 0, 0);
        var side = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 0, 0, 0) };
        side.Controls.Add(CashCard()); side.Controls.Add(AlertsCard()); body.Controls.Add(side, 1, 0);
        return body;
    }

    private Control Orders()
    {
        var card = Ui.Card(); card.Margin = new Padding(0, 0, 12, 0);
        var title = Ui.Label(Language.T("Commandes récentes", "Recent orders"), 15, true); title.Location = new Point(18, 16); card.Controls.Add(title);
        var link = Ui.Label(Language.T("Toutes les commandes →", "All orders →"), 9, true); link.ForeColor = ThemeManager.Current.Accent; link.Anchor = AnchorStyles.Top | AnchorStyles.Right; link.Location = new Point(650, 20); card.Controls.Add(link);
        var grid = new DataGridView { Dock = DockStyle.Bottom, Height = 390, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BorderStyle = BorderStyle.None, BackgroundColor = ThemeManager.Current.Surface, GridColor = ThemeManager.Current.SurfaceAlt, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = ThemeManager.Current.Surface, ForeColor = ThemeManager.Current.Muted, Font = new Font("Segoe UI", 8, FontStyle.Bold) };
        grid.DefaultCellStyle = new DataGridViewCellStyle { BackColor = ThemeManager.Current.Surface, ForeColor = ThemeManager.Current.Text, SelectionBackColor = ThemeManager.Current.Selection, SelectionForeColor = ThemeManager.Current.Text };
        try { grid.DataSource = TableauDeBordRepository.CommandesRecentes(); } catch { grid.DataSource = new[] { new { Ticket = "PR-2026-000153", Client = "Fotso Larissa", Service = "Lavage + repassage", Recuperation = "Livraison", Total = "3 000 FCFA", Paiement = "Partiellement payé", Statut = "Déposée" }, new { Ticket = "PR-2026-000152", Client = "Ndongo Paul", Service = "Lavage express", Recuperation = "Retrait", Total = "2 600 FCFA", Paiement = "Payé", Statut = "En lavage" } }; }
        card.Controls.Add(grid); return card;
    }

    private Control CashCard()
    {
        var card = Ui.Card(); card.Width = 340; card.Height = 240; card.BackColor = ThemeManager.Current.Sidebar;
        var label = Ui.Label(Language.T("Encaissé aujourd'hui · 27/11/2026", "Collected today · 27/11/2026"), 9); label.ForeColor = ThemeManager.Current.SidebarMuted; card.Controls.Add(label);
        var total = Ui.Label("52 500 FCFA", 27, true); total.ForeColor = ThemeManager.Current.Accent; total.Location = new Point(16, 40); card.Controls.Add(total);
        var lines = Ui.Label("Espèces                         24 000 FCFA\nOrange Money                  17 500 FCFA\nMTN Mobile Money             11 000 FCFA", 9); lines.ForeColor = ThemeManager.Current.OnSidebar; lines.Location = new Point(16, 98); card.Controls.Add(lines); return card;
    }

    private Control AlertsCard()
    {
        var card = Ui.Card(); card.Width = 340; card.Height = 190; var title = Ui.Label(Language.T("Alertes", "Alerts"), 15, true); card.Controls.Add(title); var text = Ui.Label(Language.T("Email non envoyé\nÀ vendre\n\nVoir tout →", "Email not sent\nFor sale\n\nView all →"), 10); text.Location = new Point(18, 52); card.Controls.Add(text); return card;
    }
}
