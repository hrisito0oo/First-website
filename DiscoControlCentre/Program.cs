using DiscoControlCentre.Forms;

namespace DiscoControlCentre;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
