namespace WinUIExpand;

/// <summary>How hosted Fluent content picks its light/dark appearance.</summary>
public enum ThemeMode
{
    /// <summary>Follow the Windows app theme (light/dark) chosen by the user.</summary>
    System = 0,

    /// <summary>Always light, regardless of the Windows setting.</summary>
    Light = 1,

    /// <summary>Always dark, regardless of the Windows setting.</summary>
    Dark = 2,
}

/// <summary>
/// System backdrop applied to a host window via DWM
/// (<c>DWMWA_SYSTEMBACKDROP_TYPE</c>). Mica and Acrylic system backdrops need
/// Windows 11 (build 22000+); below that they degrade gracefully.
/// </summary>
public enum BackdropKind
{
    /// <summary>No system backdrop; the window keeps its normal background.</summary>
    None = 0,

    /// <summary>Mica: opaque, tinted by the desktop wallpaper. Windows 11+.</summary>
    Mica = 1,

    /// <summary>Acrylic: translucent blur. Windows 11+ as a system backdrop.</summary>
    Acrylic = 2,

    /// <summary>Mica Alt: stronger tint, meant for tabbed windows. Windows 11 22H2+.</summary>
    MicaAlt = 3,
}

/// <summary>What <c>Expand()</c> should do when a feature cannot be applied.</summary>
public enum FallbackMode
{
    /// <summary>
    /// Apply everything that works, skip the rest, and report the result as
    /// <see cref="ExpandStatus.Degraded"/> / <see cref="ExpandStatus.Unsupported"/>.
    /// This is the default: expanding WinUI into an existing app should never
    /// crash that app just because it runs on an older Windows build.
    /// </summary>
    DegradeGracefully = 0,

    /// <summary>
    /// Throw instead of degrading. Useful in development to catch an
    /// unsupported configuration early; risky in production.
    /// </summary>
    Throw = 1,
}

/// <summary>The kind of application WinUI is being expanded into.</summary>
public enum HostKind
{
    /// <summary>Not specified / could not be detected; detected at Expand() time.</summary>
    Unknown = 0,

    /// <summary>A raw Win32 window (HWND).</summary>
    Win32 = 1,

    /// <summary>A WPF application.</summary>
    Wpf = 2,

    /// <summary>A Windows Forms application.</summary>
    WinForms = 3,

    /// <summary>
    /// Already a WinUI 3 application. Theming/backdrop helpers still apply,
    /// but XAML Islands hosting is redundant there.
    /// </summary>
    WinUI3 = 4,
}

/// <summary>
/// How much of the WinUI expansion experience a Windows build can support.
/// Derived purely from the OS build number; see <see cref="CapabilityDetector"/>.
/// </summary>
public enum SupportLevel
{
    /// <summary>Below Windows 10 1809 (build 17763). Nothing can be applied.</summary>
    Unsupported = 0,

    /// <summary>
    /// Windows 10 1809+ (build 17763+). XAML Islands hosting and Fluent
    /// theming of hosted content work; system backdrops do not.
    /// </summary>
    Islands = 1,

    /// <summary>
    /// Windows 11+ (build 22000+). Everything: Islands, Fluent theming,
    /// Mica/Acrylic system backdrops, immersive dark title bar.
    /// </summary>
    FullWinUI3 = 2,
}

/// <summary>Severity of a validation issue or an expansion message.</summary>
public enum MessageSeverity
{
    Info = 0,
    Warning = 1,
    Error = 2,
}

/// <summary>Outcome of an <c>Expand()</c> call.</summary>
public enum ExpandStatus
{
    /// <summary>Everything requested was applied.</summary>
    Success = 0,

    /// <summary>
    /// The expansion ran, but at least one requested feature was skipped
    /// (usually because the Windows build is too old for it).
    /// </summary>
    Degraded = 1,

    /// <summary>The Windows build is below the minimum (1809); nothing was applied.</summary>
    Unsupported = 2,

    /// <summary>The expansion failed (invalid options, bad window handle, exception).</summary>
    Failed = 3,
}
