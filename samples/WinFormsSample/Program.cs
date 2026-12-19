namespace WinFormsSample;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Implicit usings supply System and System.Windows.Forms.
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
