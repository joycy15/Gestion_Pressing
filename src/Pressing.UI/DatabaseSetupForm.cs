using Pressing.DAL;

namespace Pressing.UI;

public sealed class DatabaseSetupForm : Form
{
    private readonly TextBox host = Field("localhost");
    private readonly TextBox port = Field("5432");
    private readonly ComboBox database = new() { Width = 300, Height = 34, DropDownStyle = ComboBoxStyle.DropDown };
    private readonly TextBox user = Field("postgres");
    private readonly TextBox password = Field("2002");
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.Firebrick };
    private static TextBox Field(string value) => new() { Text = value, Width = 300, Height = 34 };

    public DatabaseSetupForm()
    {
        Text = "Connexion a PostgreSQL"; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ClientSize = new Size(500, 520); BackColor = Color.White;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(25), ColumnCount = 2, RowCount = 11 }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.Controls.Add(new Label { Text = "Base de donnees", AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold) }, 0, 0); layout.SetColumnSpan(layout.GetControlFromPosition(0, 0)!, 2);
        Add(layout, "Serveur", host, 1); Add(layout, "Port", port, 2); Add(layout, "Base", database, 3); Add(layout, "Utilisateur", user, 4); Add(layout, "Mot de passe", password, 5); password.UseSystemPasswordChar = true;
        var list = Ui.Button("Lister les bases PostgreSQL"); list.Click += Lister; layout.Controls.Add(list, 1, 6); var save = Ui.Button("Tester et continuer", true); save.Click += Test; layout.Controls.Add(save, 1, 7); var init = Ui.Button("Creer / initialiser avec les scripts SQL"); init.Click += Initialiser; layout.Controls.Add(init, 1, 8); layout.Controls.Add(status, 1, 9); Controls.Add(layout);
    }
    private static void Add(TableLayoutPanel l, string label, Control c, int row) { l.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row); l.Controls.Add(c, 1, row); }
    private void Lister(object? sender, EventArgs e)
    {
        if (!int.TryParse(port.Text, out var portValue)) { status.Text = "Port PostgreSQL invalide."; return; }
        try
        {
            status.ForeColor = Color.DarkGreen; status.Text = "Recherche des bases PostgreSQL...";
            var bases = DatabaseBootstrapper.ListerBases(host.Text.Trim(), portValue, user.Text.Trim(), password.Text);
            database.Items.Clear(); database.Items.AddRange(bases.ToArray());
            if (bases.Count == 0) { status.Text = "Aucune base utilisateur trouvee."; return; }
            var choix = bases.FirstOrDefault(x => x.Equals("Gestion_Pressing", StringComparison.OrdinalIgnoreCase)) ?? bases.FirstOrDefault(x => x.Equals("pressing_db", StringComparison.OrdinalIgnoreCase)) ?? bases.First();
            database.Text = choix; status.Text = $"{bases.Count} base(s) trouvee(s). Base selectionnee : {choix}.";
        }
        catch (Exception ex) { status.ForeColor = Color.Firebrick; status.Text = ErreurBase.Message(ex); }
    }
    private void Test(object? sender, EventArgs e)
    {
        status.Text = ""; if (string.IsNullOrWhiteSpace(database.Text)) { status.Text = "Cliquez sur Lister les bases, puis selectionnez la base importee."; return; } var cs = ChaineConnexion(); Configuration.DefinirChaineConnexion(cs);
        if (Database.TesterConnexion(out var error)) { Configuration.EnregistrerChaineConnexion(cs); DialogResult = DialogResult.OK; } else status.Text = error;
    }
    private void Initialiser(object? sender, EventArgs e)
    {
        status.Text = "Initialisation en cours..."; if (!int.TryParse(port.Text, out var portValue)) { status.Text = "Port PostgreSQL invalide."; return; } if (string.IsNullOrWhiteSpace(database.Text)) { status.Text = "Saisissez le nom de la base a initialiser."; return; }
        var scripts = Path.Combine(AppContext.BaseDirectory, "database");
        if (DatabaseBootstrapper.Initialiser(host.Text.Trim(), portValue, user.Text.Trim(), password.Text, database.Text.Trim(), scripts, out var message)) { var cs = ChaineConnexion(); Configuration.DefinirChaineConnexion(cs); Configuration.EnregistrerChaineConnexion(cs); status.ForeColor = Color.DarkGreen; status.Text = message; DialogResult = DialogResult.OK; } else { status.ForeColor = Color.Firebrick; status.Text = message; }
    }
    private string ChaineConnexion() => $"Host={host.Text.Trim()};Port={port.Text.Trim()};Database={database.Text.Trim()};Username={user.Text.Trim()};Password={password.Text}";
}
