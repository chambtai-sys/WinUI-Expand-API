using System.Windows;
using WinUIExpand;

// The entry-point type and its namespace share the name "WinUIExpand", so an
// alias keeps the call unambiguous. The canonical chain it stands for is:
//   WinUIExpand.For(app).UseFluentTheme(ThemeMode.System)
//              .AddXamlIslands().WithMicaBackdrop().Expand()
using Expand = WinUIExpand.WinUIExpand;

namespace WpfSample;

public partial class App : Application
{
    // Keep the result for the app's lifetime: disposing it releases whatever
    // the expansion holds for the host window.
    private ExpandResult? _expansion;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Expand before the first window is shown so the Fluent theme, XAML
        // Islands host and Mica backdrop apply from the first frame.
        string expandStatus;
        try
        {
            _expansion = Expand.For(this)
                .UseFluentTheme(ThemeMode.System) // Light / Dark / System
                .AddXamlIslands()
                .WithMicaBackdrop()               // BackdropKind.Mica; Acrylic/MicaAlt/None are the alternatives
                .Expand();

            // Degradation is reported, never hidden: on Windows 10 the
            // status is Degraded and IsMicaActive is false, because Mica
            // needs Windows 11.
            expandStatus =
                $"{_expansion.Status} — Mica active: {_expansion.IsMicaActive}, " +
                $"XAML Islands active: {_expansion.IsXamlIslandsActive} ({_expansion})";
        }
        catch (Exception ex)
        {
            // Degrade gracefully: the app still runs with classic WPF styling
            // on machines where expansion is unavailable (e.g. pre-1809).
            expandStatus = $"Expansion unavailable, continuing classic: {ex.Message}";
        }

        var window = new MainWindow(expandStatus);
        MainWindow = window;
        window.Show();
    }
}
