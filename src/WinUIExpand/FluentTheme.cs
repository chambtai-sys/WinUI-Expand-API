using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace WinUIExpand;

/// <summary>
/// Fluent theming helpers for WinUI content hosted inside an existing app.
/// These style the WinUI/XAML Islands content you host; they do not (and
/// cannot) restyle the host app's existing WPF/WinForms/Win32 controls —
/// those keep their own look until you replace them screen by screen.
/// </summary>
public static class FluentTheme
{
    /// <summary>Resource key under which the accent brush is published.</summary>
    public const string AccentBrushResourceKey = "WinUIExpandAccentBrush";

    /// <summary>Resource key under which the accent color is published.</summary>
    public const string AccentColorResourceKey = "WinUIExpandAccentColor";

    /// <summary>Converts a framework-independent accent to a WinUI color.</summary>
    public static Color ToWindowsColor(this AccentColor accent) =>
        Color.FromArgb(accent.A, accent.R, accent.G, accent.B);

    /// <summary>Maps <see cref="ThemeMode"/> to WinUI's <see cref="ElementTheme"/>.</summary>
    public static ElementTheme ToElementTheme(this ThemeMode theme) => theme switch
    {
        ThemeMode.Light => ElementTheme.Light,
        ThemeMode.Dark => ElementTheme.Dark,
        _ => ElementTheme.Default,
    };

    /// <summary>
    /// True when Windows is currently in dark app theme
    /// (<c>AppsUseLightTheme</c> = 0). Defaults to light when unreadable.
    /// </summary>
    public static bool IsSystemInDarkMode()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch (Exception)
        {
            // Registry unavailable (permissions, trimming, ...): assume light
            // rather than crashing the host app over a theme guess.
            return false;
        }
    }

    /// <summary>Resolves <see cref="ThemeMode.System"/> against the current Windows setting.</summary>
    public static ThemeMode Resolve(ThemeMode theme) => theme switch
    {
        ThemeMode.Light => ThemeMode.Light,
        ThemeMode.Dark => ThemeMode.Dark,
        _ => IsSystemInDarkMode() ? ThemeMode.Dark : ThemeMode.Light,
    };

    /// <summary>
    /// Applies theme (and accent, when given) to a hosted WinUI element tree.
    /// Safe to call again when the user changes the Windows theme.
    /// </summary>
    public static void Apply(FrameworkElement element, ThemeMode theme, AccentColor? accent = null)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.RequestedTheme = theme.ToElementTheme();
        if (accent is { } color)
        {
            ApplyAccent(element.Resources, color);
        }
    }

    /// <summary>Applies the full theme portion of <paramref name="options"/> to an element.</summary>
    public static void Apply(FrameworkElement element, ExpandOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Apply(element, options.Theme, options.Accent);
    }

    /// <summary>
    /// Applies theme/accent at the WinUI <see cref="Application"/> level.
    /// Returns false (with a reason) instead of throwing when WinUI refuses,
    /// e.g. changing <see cref="Application.RequestedTheme"/> after startup.
    /// </summary>
    public static bool TryApply(Application application, ExpandOptions options, out string? error)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(options);
        error = null;

        try
        {
            // ApplicationTheme has no "System": resolve it against Windows.
            // Only set it when it actually differs — setting it late in the
            // app lifetime can throw, and a no-op set is the common case.
            var desired = Resolve(options.Theme) == ThemeMode.Dark
                ? ApplicationTheme.Dark
                : ApplicationTheme.Light;
            if (application.RequestedTheme != desired)
            {
                application.RequestedTheme = desired;
            }

            if (options.Accent is { } accent)
            {
                ApplyAccent(application.Resources, accent);
            }

            return true;
        }
        catch (Exception ex)
        {
            error = $"Could not apply Fluent theme to the WinUI application: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Publishes accent resources into a dictionary. Note: this sets
    /// <c>WinUIExpandAccentBrush</c>/<c>WinUIExpandAccentColor</c> for your
    /// own bindings and overrides <c>SystemAccentColor</c>; controls already
    /// resolved through ThemeResource may only pick the override up on the
    /// next theme change. That is a WinUI resource-system limit, stated
    /// plainly rather than papered over.
    /// </summary>
    public static void ApplyAccent(ResourceDictionary resources, AccentColor accent)
    {
        ArgumentNullException.ThrowIfNull(resources);

        var color = accent.ToWindowsColor();
        resources[AccentColorResourceKey] = color;
        resources[AccentBrushResourceKey] = new SolidColorBrush(color);
        resources["SystemAccentColor"] = color;
    }
}
