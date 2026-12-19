namespace WinUIExpand;

/// <summary>
/// What a given Windows build can support. Produced by
/// <see cref="CapabilityDetector.Detect(int)"/> from a build number alone, so
/// it can be computed (and unit-tested) on any operating system.
/// </summary>
/// <param name="BuildNumber">Windows build number, e.g. 17763 (1809) or 26100 (24H2).</param>
/// <param name="SupportLevel">Overall support level for that build.</param>
public sealed record Capabilities(int BuildNumber, SupportLevel SupportLevel)
{
    /// <summary>XAML Islands hosting works (Windows 10 1809+).</summary>
    public bool SupportsXamlIslands => SupportLevel >= SupportLevel.Islands;

    /// <summary>
    /// The full WinUI 3 + Fluent experience is available (Windows 11+).
    /// Note: the Windows App SDK runtime itself also runs on 1809+, but
    /// system backdrops and the complete Fluent look need Windows 11.
    /// </summary>
    public bool SupportsFullWinUI3 => SupportLevel >= SupportLevel.FullWinUI3;

    /// <summary>Mica system backdrop (Windows 11+).</summary>
    public bool SupportsMica => BuildNumber >= CapabilityDetector.MinBackdropBuild;

    /// <summary>
    /// Acrylic as a DWM system backdrop (Windows 11+). Older Windows 10
    /// builds have composition Acrylic brushes inside XAML, but no
    /// whole-window system backdrop; this library does not fake one.
    /// </summary>
    public bool SupportsAcrylicBackdrop => BuildNumber >= CapabilityDetector.MinBackdropBuild;

    /// <summary>Mica Alt system backdrop (Windows 11 22H2+, build 22621+).</summary>
    public bool SupportsMicaAlt => BuildNumber >= CapabilityDetector.MinMicaAltBuild;

    /// <summary>Immersive dark-mode title bar via DWM (Windows 10 1809+).</summary>
    public bool SupportsImmersiveDarkMode => BuildNumber >= CapabilityDetector.MinIslandsBuild;

    /// <summary>True for Windows 11 builds (22000+).</summary>
    public bool IsWindows11 => BuildNumber >= CapabilityDetector.MinFullWinUI3Build;

    /// <summary>Whether a specific backdrop can be applied on this build.</summary>
    public bool SupportsBackdrop(BackdropKind backdrop) => backdrop switch
    {
        BackdropKind.None => true,
        BackdropKind.Mica => SupportsMica,
        BackdropKind.Acrylic => SupportsAcrylicBackdrop,
        BackdropKind.MicaAlt => SupportsMicaAlt,
        _ => false,
    };

    /// <summary>Human-readable one-liner, e.g. for logs and result messages.</summary>
    public string Description =>
        $"Windows build {BuildNumber} ({CapabilityDetector.DescribeBuild(BuildNumber)}): {SupportLevel}";
}

/// <summary>
/// Pure functions mapping a Windows build number to WinUI expansion
/// capabilities. No OS calls happen here: the Windows library reads the real
/// build number (via <c>RtlGetVersion</c>) and feeds it in, which keeps this
/// logic testable on Linux CI.
/// </summary>
public static class CapabilityDetector
{
    /// <summary>Windows 10 1809 — first build with XAML Islands. The floor.</summary>
    public const int MinIslandsBuild = 17763;

    /// <summary>Windows 11 21H2 — first build with the full WinUI 3 experience.</summary>
    public const int MinFullWinUI3Build = 22000;

    /// <summary>First build with Mica/Acrylic DWM system backdrops (Windows 11).</summary>
    public const int MinBackdropBuild = 22000;

    /// <summary>Windows 11 22H2 — first build with Mica Alt.</summary>
    public const int MinMicaAltBuild = 22621;

    /// <summary>Support level for a Windows build number.</summary>
    public static SupportLevel GetSupportLevel(int buildNumber) => buildNumber switch
    {
        >= MinFullWinUI3Build => SupportLevel.FullWinUI3,
        >= MinIslandsBuild => SupportLevel.Islands,
        _ => SupportLevel.Unsupported,
    };

    /// <summary>Full capability set for a Windows build number.</summary>
    public static Capabilities Detect(int buildNumber) =>
        new(buildNumber, GetSupportLevel(buildNumber));

    /// <summary>
    /// Capability set from an OS <see cref="Version"/> (its Build component).
    /// A null version, or one without a build component, is Unsupported.
    /// Prefer feeding the real build from <c>RtlGetVersion</c> on Windows:
    /// <c>Environment.OSVersion</c> can be shimmed by compatibility settings.
    /// </summary>
    public static Capabilities Detect(Version? osVersion) =>
        Detect(osVersion is { Build: > 0 } ? osVersion.Build : 0);

    /// <summary>
    /// Friendly name for well-known builds; falls back to a generic
    /// description for builds in between.
    /// </summary>
    public static string DescribeBuild(int buildNumber) => buildNumber switch
    {
        <= 0 => "unknown build",
        < 10240 => "pre-Windows 10",
        < 17763 => "Windows 10 before 1809",
        17763 => "Windows 10 1809",
        < 18362 => "Windows 10 1809-era",
        18362 or 18363 => "Windows 10 1903/1909",
        < 19041 => "Windows 10 1909-era",
        19041 or 19042 or 19043 or 19044 or 19045 => "Windows 10 2004-22H2",
        < 22000 => "Windows 10 (late)",
        22000 => "Windows 11 21H2",
        < 22621 => "Windows 11 21H2-era",
        22621 or 22631 => "Windows 11 22H2/23H2",
        < 26100 => "Windows 11 23H2-era",
        26100 => "Windows 11 24H2",
        _ => "Windows 11 or later",
    };
}
