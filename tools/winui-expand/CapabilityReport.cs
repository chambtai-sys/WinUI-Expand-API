using System.Runtime.InteropServices;
using System.Text;

namespace WinUIExpand.Cli;

/// <summary>
/// Pure-logic mirror of the core capability rules, so the CLI can report on
/// any machine (including Linux/macOS) without referencing the Windows-only
/// library. Keep the build thresholds in sync with the core
/// <c>CapabilityDetector</c>:
///   17763 = Windows 10 1809  (XAML Islands / WinUI Expand floor)
///   22000 = Windows 11 21H2  (Mica + Acrylic system backdrops)
///   22621 = Windows 11 22H2  (Mica Alt)
/// </summary>
internal sealed record CapabilityReport(bool IsWindows, int? Build, string OsDescription)
{
    public const int MinBuild = 17763;        // Windows 10 1809
    public const int MicaBuild = 22000;       // Windows 11 21H2
    public const int AcrylicBuild = 22000;    // Windows 11 21H2
    public const int MicaAltBuild = 22621;    // Windows 11 22H2

    public bool IsSupported => IsWindows && Build is >= MinBuild;
    public bool SupportsFluentTheme => IsSupported;
    public bool SupportsXamlIslands => IsSupported;
    public bool SupportsMica => IsWindows && Build is >= MicaBuild;
    public bool SupportsAcrylicBackdrop => IsWindows && Build is >= AcrylicBuild;
    public bool SupportsMicaAlt => IsWindows && Build is >= MicaAltBuild;

    /// <summary>BackdropKind the app should ask for on this machine.</summary>
    public string RecommendedBackdrop =>
        SupportsMica ? "Mica" : "None";

    public string WindowsEdition => (IsWindows, Build) switch
    {
        (false, _) => "not Windows",
        (true, >= MicaBuild) => "Windows 11",
        (true, >= MinBuild) => "Windows 10 (1809 or newer)",
        (true, >= 10240) => "Windows 10 (before 1809)",
        (true, _) => "Windows (older than Windows 10)",
    };

    /// <summary>Report for the machine the CLI is running on.</summary>
    public static CapabilityReport ForCurrentOs()
    {
        bool isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        int? build = isWindows ? Environment.OSVersion.Version.Build : null;
        return new CapabilityReport(isWindows, build, RuntimeInformation.OSDescription);
    }

    /// <summary>Report for a hypothetical Windows build (the --build preview).</summary>
    public static CapabilityReport ForBuild(int build)
    {
        return new CapabilityReport(
            IsWindows: true,
            Build: build,
            OsDescription: $"Windows build {build} (simulated via --build)");
    }

    public string Render()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"OS:                  {OsDescription}");
        sb.AppendLine($"Edition:             {WindowsEdition}");
        sb.AppendLine($"Build:               {(Build?.ToString() ?? "n/a")}");
        sb.AppendLine($"WinUI Expand:        {YesNo(IsSupported)}" +
                      (IsSupported ? string.Empty : $"  (needs Windows 10 1809 / build {MinBuild}+)"));
        sb.AppendLine($"Fluent theme:        {YesNo(SupportsFluentTheme)}");
        sb.AppendLine($"XAML Islands:        {YesNo(SupportsXamlIslands)}");
        sb.AppendLine($"Mica backdrop:       {YesNo(SupportsMica)}" +
                      (SupportsMica ? string.Empty : $"  (needs Windows 11 / build {MicaBuild}+)"));
        sb.AppendLine($"Acrylic backdrop:    {YesNo(SupportsAcrylicBackdrop)}" +
                      (SupportsAcrylicBackdrop ? string.Empty : $"  (needs Windows 11 / build {AcrylicBuild}+)"));
        sb.AppendLine($"Mica Alt backdrop:   {YesNo(SupportsMicaAlt)}" +
                      (SupportsMicaAlt ? string.Empty : $"  (needs Windows 11 22H2 / build {MicaAltBuild}+)"));
        sb.AppendLine($"Recommended backdrop: {RecommendedBackdrop}");
        if (IsSupported && !SupportsMica)
        {
            sb.AppendLine("Note: Mica is unavailable here; expansion still works and " +
                          "degrades gracefully (check IsMicaActive on the result).");
        }

        return sb.ToString().TrimEnd();
    }

    private static string YesNo(bool value) => value ? "yes" : "no";
}
