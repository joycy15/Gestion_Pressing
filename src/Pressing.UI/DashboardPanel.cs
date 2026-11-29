using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class DashboardPanel : UserControl
{
    private readonly FlowLayoutPanel cards = new() { Dock = DockStyle.Top, Height = 125, WrapContents = false };
    private readonly DataGridView table = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BorderStyle = BorderStyle.None };
    public DashboardPanel(Utilisateur user)
    {
        Dock = DockStyle.Fill; Controls.Add(table); Controls.Add(cards); Load += (_, _) => LoadData();
        var intro = new Panel { Dock = DockStyle.Top, Height = 65 }; intro.Controls.Add(Ui.Label(Language.T($"Bonjour {user.Nom} 👋", $"Hello {user.Nom} 👋"), 14, true)); intro.Controls[0].Location = new Point(8, 8); Controls.Add(intro);
    }
    private void LoadData()
    {
        try
        {
            var indicateurs = TableauDeBordRepository.Indicateurs().Rows[0];
            AddCard("Commandes actives", indicateurs["commandes_actives"].ToString()!, ThemeManager.Current.Accent); AddCard("Clients", indicateurs["clients"].ToString()!, Color.FromArgb(74, 154, 113)); AddCard("Encaissé aujourd’hui", Libelles.Fcfa(Convert.ToInt32(indicateurs["encaisse_du_jour"])), Color.FromArgb(225, 151, 50)); AddCard("Alertes", indicateurs["alertes"].ToString()!, Color.FromArgb(201, 92, 104));
            var dt = TableauDeBordRepository.Statuts(); table.DataSource = dt;
            if (table.Columns["statut"] is DataGridViewColumn statut) statut.HeaderText = "Statut";
            if (table.Columns["nombre"] is DataGridViewColumn nombre) nombre.HeaderText = "Commandes";
        }
        catch (Exception ex) { table.DataSource = new[] { new { Information = ErreurBase.Message(ex) } }; }
    }
    private void AddCard(string label, string value, Color accent) { var p = Ui.Card(); p.Width = 220; p.Height = 100; p.Margin = new Padding(8); var l = Ui.Label(label, 9); l.Location = new Point(18, 16); var v = Ui.Label(value, 18, true); v.ForeColor = accent; v.Location = new Point(18, 43); p.Controls.Add(l); p.Controls.Add(v); cards.Controls.Add(p); }
}
