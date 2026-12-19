namespace WinUIExpand;

/// <summary>The kind of work one <see cref="ExpandStep"/> describes.</summary>
public enum ExpandStepKind
{
    ValidateOptions = 0,
    DetectCapabilities = 1,
    InitializeXamlIslands = 2,
    ApplyFluentTheme = 3,
    ApplyAccentColor = 4,
    ApplyBackdrop = 5,
    ApplyDarkModeTitleBar = 6,
    ReportUnsupported = 7,
}

/// <summary>
/// One ordered step of an <see cref="ExpandPlan"/>. Steps that were requested
/// but cannot run on the target build stay in the plan with
/// <see cref="WillApply"/> = <c>false</c> and a <see cref="SkipReason"/>, so
/// degradation is visible before anything runs — never silently half-applied.
/// </summary>
/// <param name="Kind">What this step does.</param>
/// <param name="Title">Short label, e.g. "Apply Mica backdrop".</param>
/// <param name="Description">What will happen, in plain language.</param>
/// <param name="WillApply">False when the step will be skipped on this build.</param>
/// <param name="SkipReason">Why it will be skipped; null when it will apply.</param>
public sealed record ExpandStep(
    ExpandStepKind Kind,
    string Title,
    string Description,
    bool WillApply,
    string? SkipReason = null);

/// <summary>
/// The ordered, capability-checked plan for one expansion: what will be
/// applied, what will be skipped, and why. Built by
/// <see cref="ExpandPlanBuilder"/> without touching the OS, so a developer
/// (or a test) can preview exactly what <c>Expand()</c> will do on any
/// Windows build before running it.
/// </summary>
public sealed record ExpandPlan(
    ExpandOptions Options,
    Capabilities Capabilities,
    IReadOnlyList<ExpandStep> Steps,
    IReadOnlyList<ValidationIssue> ValidationIssues)
{
    /// <summary>True when the target build can run at least part of the expansion.</summary>
    public bool IsViable =>
        Capabilities.SupportLevel != SupportLevel.Unsupported &&
        !ValidationIssues.Any(issue => issue.IsError);

    /// <summary>True when at least one requested feature will be skipped.</summary>
    public bool WillDegrade => Steps.Any(step => !step.WillApply);

    /// <summary>Steps that will actually run, in order.</summary>
    public IEnumerable<ExpandStep> ApplyingSteps => Steps.Where(step => step.WillApply);

    /// <summary>Requested steps that will be skipped on this build, in order.</summary>
    public IEnumerable<ExpandStep> SkippedSteps => Steps.Where(step => !step.WillApply);

    /// <summary>One-line summary for logs.</summary>
    public string Summary =>
        $"{Capabilities.Description}; {ApplyingSteps.Count()} step(s) apply, " +
        $"{SkippedSteps.Count()} skipped.";
}

/// <summary>Builds an <see cref="ExpandPlan"/> from options + capabilities.</summary>
public static class ExpandPlanBuilder
{
    /// <summary>Plan for the given options on the given Windows build number.</summary>
    public static ExpandPlan Build(ExpandOptions options, int buildNumber) =>
        Build(options, CapabilityDetector.Detect(buildNumber));

    /// <summary>Plan for the given options under the given capabilities.</summary>
    public static ExpandPlan Build(ExpandOptions options, Capabilities capabilities)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(capabilities);

        var issues = options.Validate();
        var steps = new List<ExpandStep>
        {
            new(ExpandStepKind.ValidateOptions, "Validate options",
                "Check the requested theme, accent, backdrop and fallback for mistakes.",
                WillApply: true),
            new(ExpandStepKind.DetectCapabilities, "Detect capabilities",
                $"Read the Windows build and classify support. Target: {capabilities.Description}.",
                WillApply: true),
        };

        if (capabilities.SupportLevel == SupportLevel.Unsupported)
        {
            // Nothing else can run; keep requested features visible as skipped.
            if (options.EnableXamlIslands)
            {
                steps.Add(Skipped(ExpandStepKind.InitializeXamlIslands, "Initialize XAML Islands",
                    capabilities, CapabilityDetector.MinIslandsBuild));
            }

            steps.Add(Skipped(ExpandStepKind.ApplyFluentTheme, "Apply Fluent theme",
                capabilities, CapabilityDetector.MinIslandsBuild));

            if (options.Backdrop != BackdropKind.None)
            {
                steps.Add(Skipped(ExpandStepKind.ApplyBackdrop, $"Apply {options.Backdrop} backdrop",
                    capabilities, CapabilityDetector.MinBackdropBuild));
            }

            steps.Add(new ExpandStep(ExpandStepKind.ReportUnsupported, "Report unsupported",
                "Windows 10 1809 (build 17763) or later is required; the host app " +
                "keeps running unchanged.",
                WillApply: true));

            return new ExpandPlan(options, capabilities, steps, issues);
        }

        if (options.EnableXamlIslands)
        {
            steps.Add(options.Host == HostKind.WinUI3
                ? new ExpandStep(ExpandStepKind.InitializeXamlIslands, "Initialize XAML Islands",
                    "Host WinUI controls inside the existing windows.",
                    WillApply: false,
                    SkipReason: "Redundant inside a WinUI 3 app; use WinUI controls directly.")
                : new ExpandStep(ExpandStepKind.InitializeXamlIslands, "Initialize XAML Islands",
                    "Start the Windows XAML manager for this thread so WinUI controls " +
                    "can be hosted inside the existing windows.",
                    WillApply: capabilities.SupportsXamlIslands,
                    SkipReason: capabilities.SupportsXamlIslands
                        ? null
                        : $"Requires Windows 10 1809+ (build {CapabilityDetector.MinIslandsBuild}+)."));
        }

        steps.Add(new ExpandStep(ExpandStepKind.ApplyFluentTheme, "Apply Fluent theme",
            options.Theme switch
            {
                ThemeMode.Light => "Force light Fluent theming on hosted content.",
                ThemeMode.Dark => "Force dark Fluent theming on hosted content.",
                _ => "Follow the Windows light/dark app theme on hosted content.",
            },
            WillApply: true));

        if (options.Accent is { } accent)
        {
            steps.Add(new ExpandStep(ExpandStepKind.ApplyAccentColor, "Apply accent color",
                $"Use {accent.ToHex()} as the Fluent accent for hosted content.",
                WillApply: true));
        }

        if (options.Backdrop != BackdropKind.None)
        {
            var supported = capabilities.SupportsBackdrop(options.Backdrop);
            var requiredBuild = options.Backdrop == BackdropKind.MicaAlt
                ? CapabilityDetector.MinMicaAltBuild
                : CapabilityDetector.MinBackdropBuild;
            steps.Add(new ExpandStep(ExpandStepKind.ApplyBackdrop,
                $"Apply {options.Backdrop} backdrop",
                $"Set the host window's DWM system backdrop to {options.Backdrop}.",
                WillApply: supported,
                SkipReason: supported
                    ? null
                    : $"{options.Backdrop} system backdrop requires build {requiredBuild}+; " +
                      $"this build is {capabilities.BuildNumber}. The window keeps its " +
                      "normal background."));
        }

        // A light theme needs no dark title bar; dark/system do.
        if (options.Theme != ThemeMode.Light)
        {
            steps.Add(new ExpandStep(ExpandStepKind.ApplyDarkModeTitleBar,
                "Match title bar to theme",
                options.Theme == ThemeMode.Dark
                    ? "Ask DWM for an immersive dark title bar."
                    : "Ask DWM for a title bar matching the Windows app theme.",
                WillApply: capabilities.SupportsImmersiveDarkMode,
                SkipReason: capabilities.SupportsImmersiveDarkMode
                    ? null
                    : $"Requires Windows 10 1809+ (build {CapabilityDetector.MinIslandsBuild}+)."));
        }

        return new ExpandPlan(options, capabilities, steps, issues);
    }

    private static ExpandStep Skipped(
        ExpandStepKind kind, string title, Capabilities capabilities, int requiredBuild) =>
        new(kind, title, "Requested, but this Windows build is too old.",
            WillApply: false,
            SkipReason: $"Requires build {requiredBuild}+; this build is {capabilities.BuildNumber}.");
}
