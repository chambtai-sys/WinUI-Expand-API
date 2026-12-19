namespace WinUIExpand;

/// <summary>
/// Entry point for expanding WinUI into an existing Win32, WPF or WinForms
/// application that you own and rebuild:
///
/// <code>
/// var result = WinUIExpand.For(app)
///     .UseFluentTheme(ThemeMode.System)
///     .AddXamlIslands()
///     .WithMicaBackdrop()
///     .Expand();
/// </code>
///
/// Honest limits: this cannot force-convert a closed/third-party app, and it
/// does not auto-convert existing legacy controls. It gives your app XAML
/// Islands hosting, Fluent theming for hosted WinUI content, and DWM system
/// backdrops — incrementally, screen by screen. Requires Windows 10 1809+;
/// Mica/Acrylic backdrops require Windows 11 and degrade gracefully below it.
/// </summary>
public static class WinUIExpand
{
    /// <summary>
    /// Starts an expansion for a host application object: a WPF
    /// <c>Application</c>, a WinForms <c>Form</c>/<c>Control</c>, a WinUI 3
    /// <c>Application</c>, or any object exposing a public <c>IntPtr Handle</c>.
    /// Call it on the UI thread, ideally after the main window exists so its
    /// handle is available for backdrop/title-bar steps.
    /// </summary>
    public static ExpandBuilder For(object app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return new ExpandBuilder(app, IntPtr.Zero);
    }

    /// <summary>Starts an expansion for a raw Win32 window handle.</summary>
    public static ExpandBuilder For(IntPtr hwnd) => ForWindow(hwnd);

    /// <summary>Starts an expansion for a raw Win32 window handle.</summary>
    public static ExpandBuilder ForWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            throw new ArgumentException(
                "A valid window handle is required.", nameof(hwnd));
        }

        return new ExpandBuilder(null, hwnd)
            .WithHostKind(HostKind.Win32);
    }

    /// <summary>One-shot expansion of a host app with prebuilt options.</summary>
    public static ExpandResult Apply(object app, ExpandOptions options)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(options);
        return new ExpandBuilder(app, IntPtr.Zero).WithOptions(options).Expand();
    }

    /// <summary>One-shot expansion of a window handle with prebuilt options.</summary>
    public static ExpandResult Apply(IntPtr hwnd, ExpandOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return ForWindow(hwnd).WithOptions(options).Expand();
    }
}

/// <summary>
/// Fluent builder returned by <see cref="WinUIExpand.For(object)"/>.
/// Configure, optionally preview with <see cref="BuildPlan()"/>, then commit
/// with <see cref="Expand"/>. Not thread-safe; use on the host's UI thread.
/// </summary>
public sealed class ExpandBuilder
{
    private readonly object? _host;
    private readonly IntPtr _hwnd;
    private ExpandOptions _options = new();
    private Action<ExpandResult>? _onFallback;

    internal ExpandBuilder(object? host, IntPtr hwnd)
    {
        _host = host;
        _hwnd = hwnd;
    }

    /// <summary>The options accumulated so far (immutable snapshot).</summary>
    public ExpandOptions Options => _options;

    /// <summary>Replaces all options at once; later fluent calls refine them.</summary>
    public ExpandBuilder WithOptions(ExpandOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        return this;
    }

    /// <summary>
    /// Fluent light/dark theming for hosted WinUI content and the title bar.
    /// Existing host controls keep their own look — theming applies to the
    /// WinUI content you host, not by magic to the whole legacy UI.
    /// </summary>
    /// <param name="theme">Light, Dark, or follow Windows (System).</param>
    /// <param name="accent">Accent color, or null to keep the Windows system accent.</param>
    public ExpandBuilder UseFluentTheme(ThemeMode theme, AccentColor? accent = null)
    {
        _options = _options with { Theme = theme, Accent = accent ?? _options.Accent };
        return this;
    }

    /// <summary>Fluent theming with an accent given as <c>#RRGGBB</c> hex.</summary>
    public ExpandBuilder UseFluentTheme(ThemeMode theme, string accentHex) =>
        UseFluentTheme(theme, AccentColor.FromHex(accentHex));

    /// <summary>
    /// Initializes XAML Islands hosting on this thread so WinUI controls can
    /// live inside the existing windows. Attach islands afterwards with
    /// <see cref="XamlIslandHost.Attach"/>.
    /// </summary>
    public ExpandBuilder AddXamlIslands(bool enable = true)
    {
        _options = _options with { EnableXamlIslands = enable };
        return this;
    }

    /// <summary>Sets the DWM system backdrop for the host window.</summary>
    public ExpandBuilder WithBackdrop(BackdropKind backdrop)
    {
        _options = _options with { Backdrop = backdrop };
        return this;
    }

    /// <summary>
    /// Mica backdrop (Windows 11+). Below Windows 11 this degrades
    /// gracefully: the window keeps its normal background and the result
    /// reports <see cref="ExpandResult.IsMicaActive"/> = false.
    /// </summary>
    public ExpandBuilder WithMicaBackdrop() => WithBackdrop(BackdropKind.Mica);

    /// <summary>Mica Alt backdrop (Windows 11 22H2+), for tabbed windows.</summary>
    public ExpandBuilder WithMicaAltBackdrop() => WithBackdrop(BackdropKind.MicaAlt);

    /// <summary>
    /// Acrylic system backdrop (Windows 11+ as a whole-window backdrop;
    /// degrades gracefully below that).
    /// </summary>
    public ExpandBuilder WithAcrylicBackdrop() => WithBackdrop(BackdropKind.Acrylic);

    /// <summary>No system backdrop.</summary>
    public ExpandBuilder WithNoBackdrop() => WithBackdrop(BackdropKind.None);

    /// <summary>
    /// What happens when a feature cannot be applied: degrade gracefully
    /// (default, reported in the result) or throw.
    /// </summary>
    public ExpandBuilder WithFallback(FallbackMode fallback)
    {
        _options = _options with { Fallback = fallback };
        return this;
    }

    /// <summary>
    /// Registers a callback invoked with the result whenever the expansion
    /// degrades, is unsupported, or fails (instead of fully succeeding).
    /// Use it to log or to switch your UI to a fallback presentation.
    /// </summary>
    public ExpandBuilder WithFallback(Action<ExpandResult> onDegraded)
    {
        ArgumentNullException.ThrowIfNull(onDegraded);
        _onFallback = onDegraded;
        return this;
    }

    /// <summary>
    /// States the host kind explicitly instead of detecting it from the
    /// object passed to <c>For(...)</c>.
    /// </summary>
    public ExpandBuilder WithHostKind(HostKind host)
    {
        _options = _options with { Host = host };
        return this;
    }

    /// <summary>
    /// Previews what <see cref="Expand"/> will do on this machine, without
    /// applying anything: ordered steps, which will apply, which will be
    /// skipped and why.
    /// </summary>
    public ExpandPlan BuildPlan() =>
        ExpandPlanBuilder.Build(_options, WindowsCapabilityDetector.DetectCurrent());

    /// <summary>
    /// Previews what <see cref="Expand"/> would do on a specific Windows
    /// build (e.g. 17763 for 1809, 22000 for Windows 11). Pure preview;
    /// nothing is applied.
    /// </summary>
    public ExpandPlan BuildPlan(int windowsBuildNumber) =>
        ExpandPlanBuilder.Build(_options, windowsBuildNumber);

    /// <summary>
    /// Commits the expansion and returns its result handle. Check
    /// <see cref="ExpandResult.Status"/> / <see cref="ExpandResult.Messages"/>:
    /// degradation on older Windows builds is reported, never hidden.
    /// With <see cref="FallbackMode.DegradeGracefully"/> (default) this does
    /// not throw for unsupported/degraded outcomes; with
    /// <see cref="FallbackMode.Throw"/> it does.
    /// </summary>
    public ExpandResult Expand() =>
        ExpandEngine.Execute(_host, _hwnd, _options, _onFallback);
}
