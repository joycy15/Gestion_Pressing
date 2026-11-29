namespace Pressing.UI;

public sealed record AppTheme(
    string Name,
    Color Background,
    Color Surface,
    Color Sidebar,
    Color Accent,
    Color Text,
    Color Muted,
    Color OnSidebar,
    Color SidebarMuted,
    Color SurfaceAlt,
    Color Selection);

public static class ThemeManager
{
    public static readonly AppTheme[] Themes =
    [
        new("Pressing", Color.FromArgb(238,245,243), Color.White, Color.FromArgb(13,57,51), Color.FromArgb(248,180,52), Color.FromArgb(21,54,50), Color.FromArgb(102,126,121), Color.White, Color.FromArgb(179,208,199), Color.FromArgb(241,246,244), Color.FromArgb(232,244,240)),
        new("Sauge", Color.FromArgb(244,249,246), Color.White, Color.FromArgb(31,74,64), Color.FromArgb(54,153,108), Color.FromArgb(31,49,43), Color.FromArgb(104,127,117), Color.White, Color.FromArgb(182,218,198), Color.FromArgb(237,247,241), Color.FromArgb(222,241,230)),
        new("Prune", Color.FromArgb(249,246,251), Color.White, Color.FromArgb(61,39,76), Color.FromArgb(151,83,177), Color.FromArgb(47,37,53), Color.FromArgb(119,101,127), Color.White, Color.FromArgb(211,184,220), Color.FromArgb(247,240,249), Color.FromArgb(239,225,244)),
        new("Soleil", Color.FromArgb(255,250,240), Color.White, Color.FromArgb(80,58,18), Color.FromArgb(220,145,35), Color.FromArgb(55,45,29), Color.FromArgb(135,119,90), Color.White, Color.FromArgb(231,207,153), Color.FromArgb(255,246,224), Color.FromArgb(250,235,199)),
        new("Nuit", Color.FromArgb(28,34,45), Color.FromArgb(38,46,60), Color.FromArgb(18,24,34), Color.FromArgb(76,179,214), Color.FromArgb(237,241,247), Color.FromArgb(163,177,195), Color.FromArgb(237,241,247), Color.FromArgb(174,194,211), Color.FromArgb(49,59,76), Color.FromArgb(54,76,95))
    ];
    public static AppTheme Current { get; private set; } = Themes[0];
    public static event Action? Changed;
    public static void Set(int index) { Current = Themes[Math.Clamp(index, 0, Themes.Length - 1)]; Changed?.Invoke(); }
}

public static class Ui
{
    public static Button Button(string text, bool primary = false) => new()
    {
        Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
        Padding = new Padding(14, 8, 14, 8), BackColor = primary ? ThemeManager.Current.Accent : ThemeManager.Current.Surface,
        ForeColor = primary ? Color.White : ThemeManager.Current.Text, FlatAppearance = { BorderSize = primary ? 0 : 1, BorderColor = ThemeManager.Current.Accent }
    };
    public static Label Label(string text, int size = 10, bool bold = false) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular), ForeColor = ThemeManager.Current.Text };
    public static Panel Card() => new() { BackColor = ThemeManager.Current.Surface, Padding = new Padding(18), Margin = new Padding(8), Dock = DockStyle.Fill };
    public static void Theme(Control root)
    {
        root.BackColor = ThemeManager.Current.Background;
        root.ForeColor = ThemeManager.Current.Text;
        foreach (Control child in root.Controls) Theme(child);
    }
}
