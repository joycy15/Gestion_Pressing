using Pressing.UI.Forms;

namespace Pressing.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new ComptoirForm());
    }
}
