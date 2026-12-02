using PentisGame.UI.Forms;

namespace PentisGame.UI;

/// <summary>
/// Punctul de intrare al aplicației.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Pornește fereastra unică a aplicației.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
