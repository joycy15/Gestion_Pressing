using Pressing.DAL;
using Pressing.Models;

namespace Pressing.UI;

public sealed class CataloguePanel : UserControl
{
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill }; private readonly DataGridView services = Grid(); private readonly DataGridView tarifs = Grid();
    public CataloguePanel()
    {
        Dock = DockStyle.Fill; var s = new TabPage("Services"); s.Controls.Add(services); var t = new TabPage("Grille des tarifs"); t.Controls.Add(tarifs); tabs.TabPages.Add(s); tabs.TabPages.Add(t); Controls.Add(tabs); Load += (_, _) => RefreshData();
        services.CellDoubleClick += (_, _) => EditService(); tarifs.CellEndEdit += (_, e) => EditTarif(e.RowIndex);
    }
    private static DataGridView Grid() => new() { Dock = DockStyle.Fill, ReadOnly = false, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BorderStyle = BorderStyle.None };
    private void RefreshData()
    {
        try { services.DataSource = CatalogueRepository.ListerServices(false).Select(x => new { x.IdService, Service = x.Nom, Circuit = Libelles.De(x.Circuit), Délai = $"{x.DelaiJours} jour(s)", Prioritaire = x.Prioritaire ? "Oui" : "Non", Actif = x.Actif }).ToList(); tarifs.DataSource = CatalogueRepository.ListerTousLesTarifs().Select(x => new { x.IdTypeVetement, x.IdService, Vêtement = x.NomVetement, Service = x.NomService, Prix = x.Prix }).ToList(); } catch (Exception ex) { MessageBox.Show(ErreurBase.Message(ex), "Catalogue"); }
    }
    private void EditService() { if (services.CurrentRow?.Cells["IdService"].Value is not int id) return; var item = CatalogueRepository.ServiceParId(id); if (item is null) return; using var d = new Form { Text = "Modifier le service", Size = new Size(400, 230), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog }; var name = new TextBox { Text = item.Nom, Dock = DockStyle.Top, Height = 38 }; var days = new NumericUpDown { Value = item.DelaiJours, Minimum = 1, Maximum = 90, Dock = DockStyle.Top, Height = 38 }; var active = new CheckBox { Text = "Service actif", Checked = item.Actif, Dock = DockStyle.Top, Height = 32 }; var ok = Ui.Button("Enregistrer", true); ok.Dock = DockStyle.Bottom; ok.Click += (_, _) => { item.Nom = name.Text; item.DelaiJours = (int)days.Value; item.Actif = active.Checked; CatalogueRepository.ModifierService(item); d.DialogResult = DialogResult.OK; }; d.Controls.Add(ok); d.Controls.Add(active); d.Controls.Add(days); d.Controls.Add(name); if (d.ShowDialog(FindForm()) == DialogResult.OK) RefreshData(); }
    private void EditTarif(int row) { if (row < 0 || tarifs.Rows[row].Cells["IdTypeVetement"].Value is not int v || tarifs.Rows[row].Cells["IdService"].Value is not int s || !int.TryParse(tarifs.Rows[row].Cells["Prix"].Value?.ToString(), out int p) || p <= 0) { MessageBox.Show("Le prix doit être un entier positif."); RefreshData(); return; } try { CatalogueRepository.EnregistrerTarif(v, s, p); } catch (Exception ex) { MessageBox.Show(ErreurBase.Message(ex)); RefreshData(); } }
}
