namespace WinUIExpand.Core.Tests;

public class ExpandPlanTests
{
    private static ExpandOptions FullRequest => new()
    {
        Theme = ThemeMode.System,
        Accent = AccentColor.WindowsBlue,
        Backdrop = BackdropKind.Mica,
        EnableXamlIslands = true,
        Host = HostKind.Wpf,
    };

    [Fact]
    public void FullRequest_OnWindows11_EverythingAppliesInOrder()
    {
        var plan = ExpandPlanBuilder.Build(FullRequest, buildNumber: 26100);

        Assert.True(plan.IsViable);
        Assert.False(plan.WillDegrade);
        Assert.Equal(
            new[]
            {
                ExpandStepKind.ValidateOptions,
                ExpandStepKind.DetectCapabilities,
                ExpandStepKind.InitializeXamlIslands,
                ExpandStepKind.ApplyFluentTheme,
                ExpandStepKind.ApplyAccentColor,
                ExpandStepKind.ApplyBackdrop,
                ExpandStepKind.ApplyDarkModeTitleBar,
            },
            plan.Steps.Select(step => step.Kind).ToArray());
        Assert.All(plan.Steps, step => Assert.True(step.WillApply));
    }

    [Fact]
    public void FullRequest_OnWindows10_BackdropSkippedWithReason()
    {
        var plan = ExpandPlanBuilder.Build(FullRequest, buildNumber: 19045);

        Assert.True(plan.IsViable);
        Assert.True(plan.WillDegrade);

        var backdrop = Assert.Single(plan.Steps, s => s.Kind == ExpandStepKind.ApplyBackdrop);
        Assert.False(backdrop.WillApply);
        Assert.NotNull(backdrop.SkipReason);
        Assert.Contains("22000", backdrop.SkipReason);

        // Islands and theming still apply on 1809+.
        Assert.True(Assert.Single(plan.Steps,
            s => s.Kind == ExpandStepKind.InitializeXamlIslands).WillApply);
        Assert.True(Assert.Single(plan.Steps,
            s => s.Kind == ExpandStepKind.ApplyFluentTheme).WillApply);
    }

    [Fact]
    public void UnsupportedBuild_NothingAppliesAndReportStepPresent()
    {
        var plan = ExpandPlanBuilder.Build(FullRequest, buildNumber: 17134);

        Assert.False(plan.IsViable);
        Assert.True(plan.WillDegrade);
        Assert.Contains(plan.Steps, s => s.Kind == ExpandStepKind.ReportUnsupported && s.WillApply);
        Assert.All(
            plan.Steps.Where(s => s.Kind is ExpandStepKind.InitializeXamlIslands
                or ExpandStepKind.ApplyFluentTheme or ExpandStepKind.ApplyBackdrop),
            step =>
            {
                Assert.False(step.WillApply);
                Assert.NotNull(step.SkipReason);
            });
    }

    [Fact]
    public void MinimalOptions_OmitUnrequestedSteps()
    {
        var plan = ExpandPlanBuilder.Build(
            new ExpandOptions { Theme = ThemeMode.Light, Backdrop = BackdropKind.None },
            buildNumber: 26100);

        Assert.DoesNotContain(plan.Steps, s => s.Kind == ExpandStepKind.InitializeXamlIslands);
        Assert.DoesNotContain(plan.Steps, s => s.Kind == ExpandStepKind.ApplyAccentColor);
        Assert.DoesNotContain(plan.Steps, s => s.Kind == ExpandStepKind.ApplyBackdrop);
        // Light theme needs no dark title bar step.
        Assert.DoesNotContain(plan.Steps, s => s.Kind == ExpandStepKind.ApplyDarkModeTitleBar);
        Assert.False(plan.WillDegrade);
    }

    [Fact]
    public void IslandsInWinUI3Host_SkippedAsRedundant()
    {
        var plan = ExpandPlanBuilder.Build(
            FullRequest with { Host = HostKind.WinUI3 }, buildNumber: 26100);

        var islands = Assert.Single(plan.Steps, s => s.Kind == ExpandStepKind.InitializeXamlIslands);
        Assert.False(islands.WillApply);
        Assert.Contains("Redundant", islands.SkipReason);
        Assert.Contains(plan.ValidationIssues, issue => issue.Code == "islands-redundant");
    }

    [Fact]
    public void MicaAlt_On21H2_Skipped()
    {
        var plan = ExpandPlanBuilder.Build(
            FullRequest with { Backdrop = BackdropKind.MicaAlt }, buildNumber: 22000);

        var backdrop = Assert.Single(plan.Steps, s => s.Kind == ExpandStepKind.ApplyBackdrop);
        Assert.False(backdrop.WillApply);
        Assert.Contains("22621", backdrop.SkipReason);
    }

    [Fact]
    public void InvalidOptions_MakePlanNotViable()
    {
        var plan = ExpandPlanBuilder.Build(
            FullRequest with { Accent = AccentColor.Transparent }, buildNumber: 26100);

        Assert.False(plan.IsViable);
        Assert.Contains(plan.ValidationIssues, issue => issue.IsError);
    }

    [Fact]
    public void Summary_CountsApplyingAndSkipped()
    {
        var plan = ExpandPlanBuilder.Build(FullRequest, buildNumber: 19045);
        Assert.Contains("skipped", plan.Summary);
        Assert.Equal(plan.Steps.Count,
            plan.ApplyingSteps.Count() + plan.SkippedSteps.Count());
    }

    [Fact]
    public void Build_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(
            () => ExpandPlanBuilder.Build(null!, buildNumber: 26100));
        Assert.Throws<ArgumentNullException>(
            () => ExpandPlanBuilder.Build(new ExpandOptions(), capabilities: null!));
    }
}
