using WinUIExpand.Interop;

namespace WinUIExpand;

/// <summary>
/// Executes an <see cref="ExpandPlan"/> against the real OS. Every requested
/// feature is attempted, checked, and reported; nothing is silently
/// half-applied. With <see cref="FallbackMode.DegradeGracefully"/> failures
/// land in the <see cref="ExpandResult"/> instead of crashing the host app.
/// </summary>
internal static class ExpandEngine
{
    internal static ExpandResult Execute(
        object? host, IntPtr hwnd, ExpandOptions options, Action<ExpandResult>? onFallback)
    {
        var messages = new List<ExpandMessage>();
        var applied = new List<string>();
        var skipped = new List<string>();
        var degraded = false;
        var isMicaActive = false;
        var isBackdropActive = false;
        var isIslandsActive = false;
        ExpandPlan? plan = null;

        ExpandResult Finish(ExpandStatus status, Exception? exception = null)
        {
            var result = new ExpandResult(
                status, messages, plan, applied, skipped,
                isMicaActive, isBackdropActive, isIslandsActive, exception);
            if (status != ExpandStatus.Success)
            {
                onFallback?.Invoke(result);
            }

            return result;
        }

        void Warn(string text) => messages.Add(new ExpandMessage(MessageSeverity.Warning, text));
        void Info(string text) => messages.Add(new ExpandMessage(MessageSeverity.Info, text));

        try
        {
            // Resolve the host first so the plan knows the real host kind.
            var hostInfo = HostAdapter.Resolve(host);
            if (hwnd == IntPtr.Zero)
            {
                hwnd = hostInfo.Hwnd;
            }

            if (options.Host == HostKind.Unknown && hostInfo.Kind != HostKind.Unknown)
            {
                options = options with { Host = hostInfo.Kind };
            }

            if (hostInfo.Note is not null)
            {
                Info(hostInfo.Note);
            }

            var capabilities = WindowsCapabilityDetector.DetectCurrent();
            plan = ExpandPlanBuilder.Build(options, capabilities);
            Info($"Expanding WinUI into {options.Host} host on {capabilities.Description}.");

            foreach (var issue in plan.ValidationIssues)
            {
                messages.Add(new ExpandMessage(issue.Severity, issue.Message));
            }

            applied.Add("Validate options");
            applied.Add("Detect capabilities");

            if (plan.ValidationIssues.Any(issue => issue.IsError))
            {
                if (options.Fallback == FallbackMode.Throw)
                {
                    throw new ArgumentException(
                        "Invalid ExpandOptions: " + string.Join(" ",
                            plan.ValidationIssues.Where(i => i.IsError).Select(i => i.Message)));
                }

                return Finish(ExpandStatus.Failed);
            }

            if (capabilities.SupportLevel == SupportLevel.Unsupported)
            {
                skipped.AddRange(plan.SkippedSteps.Select(step => step.Title));
                messages.Add(new ExpandMessage(MessageSeverity.Error,
                    $"Windows build {capabilities.BuildNumber} is below the minimum " +
                    $"{CapabilityDetector.MinIslandsBuild} (Windows 10 1809). " +
                    "Nothing was applied; the host app keeps running unchanged."));
                if (options.Fallback == FallbackMode.Throw)
                {
                    throw new PlatformNotSupportedException(
                        "WinUI expansion requires Windows 10 1809 (build 17763) or later; " +
                        $"this machine reports build {capabilities.BuildNumber}.");
                }

                return Finish(ExpandStatus.Unsupported);
            }

            if (hwnd != IntPtr.Zero && !NativeMethods.IsWindow(hwnd))
            {
                Warn($"Window handle 0x{hwnd:X} is not a valid window; " +
                     "backdrop and title-bar steps will be skipped.");
                hwnd = IntPtr.Zero;
            }

            // --- XAML Islands -------------------------------------------------
            if (options.EnableXamlIslands)
            {
                if (options.Host == HostKind.WinUI3)
                {
                    skipped.Add("Initialize XAML Islands");
                    Info("XAML Islands hosting skipped: redundant inside a WinUI 3 app.");
                }
                else if (XamlIslandHost.TryInitializeForCurrentThread(out var islandsError))
                {
                    applied.Add("Initialize XAML Islands");
                    isIslandsActive = true;
                    Info("XAML Islands hosting initialized for this thread. Attach " +
                         "islands with XamlIslandHost.Attach(hwnd) and set their content.");
                }
                else
                {
                    skipped.Add("Initialize XAML Islands");
                    degraded = true;
                    Warn(islandsError ?? "XAML Islands initialization failed.");
                    if (options.Fallback == FallbackMode.Throw)
                    {
                        throw new InvalidOperationException(islandsError);
                    }
                }
            }

            // --- Fluent theme + accent ---------------------------------------
            // Remembered as this thread's island defaults so islands attached
            // later inherit the theme without extra wiring.
            XamlIslandHost.SetThreadDefaults(options.Theme, options.Accent);

            if (host is Microsoft.UI.Xaml.Application xamlApplication)
            {
                if (FluentTheme.TryApply(xamlApplication, options, out var themeError))
                {
                    applied.Add("Apply Fluent theme");
                }
                else
                {
                    skipped.Add("Apply Fluent theme");
                    degraded = true;
                    Warn(themeError ?? "Fluent theme could not be applied.");
                }
            }
            else
            {
                applied.Add("Apply Fluent theme");
                Info("Fluent theme recorded for hosted WinUI content (islands inherit " +
                     "it; FluentTheme.Apply styles individual elements). Existing " +
                     "host controls are not restyled automatically.");
            }

            if (options.Accent is { } accent)
            {
                applied.Add("Apply accent color");
                Info($"Accent color {accent.ToHex()} recorded for hosted WinUI content.");
            }

            // --- System backdrop ---------------------------------------------
            if (options.Backdrop != BackdropKind.None)
            {
                var title = $"Apply {options.Backdrop} backdrop";
                if (!capabilities.SupportsBackdrop(options.Backdrop))
                {
                    skipped.Add(title);
                    degraded = true;
                    Warn(plan!.Steps.FirstOrDefault(s => s.Kind == ExpandStepKind.ApplyBackdrop)
                             ?.SkipReason
                         ?? $"{options.Backdrop} backdrop is not supported on build " +
                            $"{capabilities.BuildNumber}.");
                }
                else if (DwmBackdrop.TryApplyBackdrop(hwnd, options.Backdrop, out var backdropError))
                {
                    applied.Add(title);
                    isBackdropActive = true;
                    isMicaActive = options.Backdrop == BackdropKind.Mica;
                    Info($"{options.Backdrop} backdrop applied to the host window.");
                }
                else
                {
                    skipped.Add(title);
                    degraded = true;
                    Warn(backdropError ?? $"{options.Backdrop} backdrop could not be applied.");
                    if (options.Fallback == FallbackMode.Throw)
                    {
                        throw new InvalidOperationException(backdropError);
                    }
                }
            }

            // --- Title bar ----------------------------------------------------
            if (options.Theme != ThemeMode.Light)
            {
                var dark = FluentTheme.Resolve(options.Theme) == ThemeMode.Dark;
                if (DwmBackdrop.TrySetDarkModeTitleBar(
                        hwnd, dark, capabilities.BuildNumber, out var titleBarError))
                {
                    applied.Add("Match title bar to theme");
                }
                else
                {
                    skipped.Add("Match title bar to theme");
                    degraded = true;
                    Warn(titleBarError ?? "Title bar theme could not be changed.");
                }
            }

            return Finish(degraded ? ExpandStatus.Degraded : ExpandStatus.Success);
        }
        catch (Exception ex) when (options.Fallback != FallbackMode.Throw)
        {
            // DegradeGracefully means exactly that: the host app must not die
            // because an expansion step surprised us.
            messages.Add(new ExpandMessage(MessageSeverity.Error,
                $"Expansion failed: {ex.Message}"));
            return Finish(ExpandStatus.Failed, ex);
        }
    }
}
