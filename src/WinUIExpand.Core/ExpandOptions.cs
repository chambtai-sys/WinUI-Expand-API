namespace WinUIExpand;

/// <summary>One problem found by <see cref="ExpandOptions.Validate"/>.</summary>
/// <param name="Severity">Warning (expansion can proceed) or Error (it cannot).</param>
/// <param name="Code">Stable machine-readable code, e.g. <c>accent-transparent</c>.</param>
/// <param name="Message">Human-readable explanation.</param>
public sealed record ValidationIssue(MessageSeverity Severity, string Code, string Message)
{
    /// <summary>True when this issue blocks expansion.</summary>
    public bool IsError => Severity == MessageSeverity.Error;
}

/// <summary>
/// Everything an expansion should do. Immutable: use <c>with</c> expressions
/// or the fluent builder in the Windows library to derive variants.
/// </summary>
public sealed record ExpandOptions
{
    /// <summary>Fluent light/dark behavior for hosted content. Default: follow Windows.</summary>
    public ThemeMode Theme { get; init; } = ThemeMode.System;

    /// <summary>
    /// Accent color for Fluent styling, or <c>null</c> to keep the Windows
    /// system accent. Default: <c>null</c>.
    /// </summary>
    public AccentColor? Accent { get; init; }

    /// <summary>
    /// System backdrop for the host window. Default: <see cref="BackdropKind.Mica"/>,
    /// which degrades gracefully below Windows 11.
    /// </summary>
    public BackdropKind Backdrop { get; init; } = BackdropKind.Mica;

    /// <summary>
    /// Initialize XAML Islands hosting so WinUI controls can live inside the
    /// existing app's windows. Default: <c>false</c> (theming/backdrop only).
    /// </summary>
    public bool EnableXamlIslands { get; init; }

    /// <summary>Degrade gracefully (default) or throw when a feature is unavailable.</summary>
    public FallbackMode Fallback { get; init; } = FallbackMode.DegradeGracefully;

    /// <summary>
    /// Kind of host app, if known. <see cref="HostKind.Unknown"/> (default)
    /// means "detect it from the object passed to <c>For(...)</c>".
    /// </summary>
    public HostKind Host { get; init; } = HostKind.Unknown;

    /// <summary>True when <see cref="Validate"/> finds no errors.</summary>
    public bool IsValid => !Validate().Any(issue => issue.IsError);

    /// <summary>
    /// Checks the options for combinations that cannot work or are almost
    /// certainly mistakes. Pure and side-effect free; called automatically by
    /// the plan builder and by <c>Expand()</c>.
    /// </summary>
    public IReadOnlyList<ValidationIssue> Validate()
    {
        var issues = new List<ValidationIssue>();

        if (!Enum.IsDefined(Theme))
        {
            issues.Add(new(MessageSeverity.Error, "theme-undefined",
                $"Theme value {(int)Theme} is not a defined ThemeMode."));
        }

        if (!Enum.IsDefined(Backdrop))
        {
            issues.Add(new(MessageSeverity.Error, "backdrop-undefined",
                $"Backdrop value {(int)Backdrop} is not a defined BackdropKind."));
        }

        if (!Enum.IsDefined(Fallback))
        {
            issues.Add(new(MessageSeverity.Error, "fallback-undefined",
                $"Fallback value {(int)Fallback} is not a defined FallbackMode."));
        }

        if (Accent is { A: 0 })
        {
            issues.Add(new(MessageSeverity.Error, "accent-transparent",
                "Accent color is fully transparent (alpha 0) and would be invisible. " +
                "Pick an opaque accent or leave Accent null to use the system accent."));
        }
        else if (Accent is { A: < 255 } accent)
        {
            issues.Add(new(MessageSeverity.Warning, "accent-translucent",
                $"Accent color {accent.ToHex()} is translucent; Fluent accent brushes " +
                "are normally opaque and may look washed out."));
        }

        if (EnableXamlIslands && Host == HostKind.WinUI3)
        {
            issues.Add(new(MessageSeverity.Warning, "islands-redundant",
                "XAML Islands hosting is redundant inside a WinUI 3 app: WinUI controls " +
                "can be used directly. The islands step will be skipped."));
        }

        // A very light accent on a forced light theme (or very dark on dark)
        // tends to disappear; warn, don't block — the developer may know best.
        if (Accent is { } themedAccent)
        {
            if (Theme == ThemeMode.Light && themedAccent.RelativeLuminance > 0.85)
            {
                issues.Add(new(MessageSeverity.Warning, "accent-low-contrast",
                    $"Accent {themedAccent.ToHex()} is very light and may be hard to see " +
                    "against a light theme."));
            }
            else if (Theme == ThemeMode.Dark && themedAccent.RelativeLuminance < 0.01)
            {
                issues.Add(new(MessageSeverity.Warning, "accent-low-contrast",
                    $"Accent {themedAccent.ToHex()} is very dark and may be hard to see " +
                    "against a dark theme."));
            }
        }

        return issues;
    }
}
