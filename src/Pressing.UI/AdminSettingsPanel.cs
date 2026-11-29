namespace Pressing.UI;

public sealed class AdminSettingsPanel : UserControl
{
    public AdminSettingsPanel()
    {
        Dock = DockStyle.Fill;
        var tabs = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false };
        var overview = Ui.Button(Language.T("Vue d'ensemble", "Overview"), true);
        var users = Ui.Button(Language.T("Utilisateurs", "Users"));
        var services = Ui.Button(Language.T("Services", "Services"));
        var prices = Ui.Button(Language.T("Vêtements et tarifs", "Garments and prices"));
        var delays = Ui.Button(Language.T("Délais et frais", "Delays and fees"));
        var email = Ui.Button(Language.T("Pressing et email", "Laundry and email"));
        tabs.Controls.AddRange([overview, users, services, prices, delays, email]);
        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        Controls.Add(content); Controls.Add(tabs);
        void Show(Control page) { content.Controls.Clear(); page.Dock = DockStyle.Fill; content.Controls.Add(page); }
        Show(Overview());
        overview.Click += (_, _) => Show(Overview()); users.Click += (_, _) => Show(new UsersPanel()); services.Click += (_, _) => Show(new CataloguePanel()); prices.Click += (_, _) => Show(new CataloguePanel()); delays.Click += (_, _) => Show(new SettingsPanel()); email.Click += (_, _) => Show(new SettingsPanel());
    }

    private Control Overview()
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 8, 0, 0) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42)); grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.Controls.Add(Card(Language.T("Utilisateurs · 5 rôles", "Users · 5 roles"), "Administrateur\nCaissier\nLaveur\nRepasseur\nLivreur"), 0, 0);
        grid.Controls.Add(Card(Language.T("Délais et frais", "Delays and fees"), "30 jours après « Prête »\n7 jours avant vente\n1 000 FCFA livraison"), 1, 0);
        grid.Controls.Add(Card(Language.T("Services", "Services"), "Lavage + repassage\nLavage express\nNettoyage à sec\nRepassage seul"), 0, 1);
        grid.Controls.Add(Card(Language.T("Grille de tarifs", "Price list"), "Chemise / chemisette   500 FCFA\nPantalon                 500 FCFA\nRobe soirée            1 500 FCFA"), 1, 1); return grid;
    }

    private static Control Card(string title, string content)
    {
        var card = Ui.Card(); var heading = Ui.Label(title, 14, true); card.Controls.Add(heading); var body = Ui.Label("\n" + content, 10); body.Location = new Point(18, 52); card.Controls.Add(body); return card;
    }
}
