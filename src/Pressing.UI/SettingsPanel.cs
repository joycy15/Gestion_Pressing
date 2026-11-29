using Pressing.DAL;

namespace Pressing.UI;

public sealed class SettingsPanel : UserControl
{
    private readonly TableLayoutPanel form = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(8) };
    private readonly Dictionary<string, TextBox> fields = new();
    public SettingsPanel()
    {
        Dock = DockStyle.Fill; var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true }; scroll.Controls.Add(form); Controls.Add(scroll); Load += (_, _) => LoadData();
    }
    private void LoadData()
    {
        try { foreach (var p in ParametreRepository.ListerTous()) { var label = Ui.Label(p.Description ?? p.Cle, 10, true); var box = new TextBox { Text = p.Valeur, Width = 450, Height = 34, Tag = p.Cle }; form.RowStyles.Add(new RowStyle(SizeType.Absolute, 48)); form.Controls.Add(label, 0, form.RowCount); form.Controls.Add(box, 1, form.RowCount); form.RowCount++; fields[p.Cle] = box; } var save = Ui.Button("Enregistrer les paramètres", true); save.Click += Save; form.Controls.Add(save, 1, form.RowCount); form.RowCount++; } catch (Exception ex) { Controls.Add(Ui.Label(ErreurBase.Message(ex))); } }
    private void Save(object? sender, EventArgs e) { try { foreach (var p in fields) ParametreRepository.Modifier(p.Key, p.Value.Text); MessageBox.Show("Paramètres enregistrés.", "PressiGest", MessageBoxButtons.OK, MessageBoxIcon.Information); } catch (Exception ex) { MessageBox.Show(ErreurBase.Message(ex)); } }
}
