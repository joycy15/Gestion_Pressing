namespace Pressing.UI;

public sealed class RolePlaceholderPanel : UserControl
{
    public RolePlaceholderPanel(string title) { Dock = DockStyle.Fill; var card = Ui.Card(); card.Width = 680; card.Height = 190; card.Anchor = AnchorStyles.None; card.Controls.Add(new Label { Text = title + "\n\n" + Language.T("Ecran opérationnel PressiGest.", "PressiGest operational screen."), AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = ThemeManager.Current.Text }); Controls.Add(card); Resize += (_, _) => card.Location = new Point((ClientSize.Width - card.Width) / 2, (ClientSize.Height - card.Height) / 2); }
}
