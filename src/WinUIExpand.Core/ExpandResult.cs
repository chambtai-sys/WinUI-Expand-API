namespace WinUIExpand;

/// <summary>One message produced while expanding.</summary>
/// <param name="Severity">Info, Warning or Error.</param>
/// <param name="Text">Human-readable message.</param>
public sealed record ExpandMessage(MessageSeverity Severity, string Text)
{
    public override string ToString() => $"[{Severity}] {Text}";
}

/// <summary>
/// Handle to a completed expansion. <c>Expand()</c> returns this (as
/// <see cref="ExpandResult"/>); disposing it releases anything the expansion
/// holds for the host window's lifetime.
/// </summary>
public interface IWinUIExpansion : IDisposable
{
    /// <summary>Overall outcome.</summary>
    ExpandStatus Status { get; }

    /// <summary>True for <see cref="ExpandStatus.Success"/> and <see cref="ExpandStatus.Degraded"/>.</summary>
    bool Succeeded { get; }

    /// <summary>Everything the expansion wants the developer to know.</summary>
    IReadOnlyList<ExpandMessage> Messages { get; }

    /// <summary>The capability-checked plan that was executed, when available.</summary>
    ExpandPlan? Plan { get; }

    /// <summary>
    /// True only when a Mica backdrop was actually applied to the host
    /// window. Degradation is reported here, never hidden: on Windows 10
    /// this is <c>false</c> even when Mica was requested.
    /// </summary>
    bool IsMicaActive { get; }
}

/// <summary>
/// Result of an <c>Expand()</c> call: what applied, what was skipped, and
/// why. Check <see cref="Status"/> (or <see cref="Succeeded"/>) and read
/// <see cref="Messages"/> instead of assuming every feature turned on.
/// </summary>
public sealed class ExpandResult : IWinUIExpansion
{
    private readonly IDisposable? _lifetime;
    private bool _disposed;

    public ExpandResult(
        ExpandStatus status,
        IReadOnlyList<ExpandMessage>? messages = null,
        ExpandPlan? plan = null,
        IReadOnlyList<string>? appliedSteps = null,
        IReadOnlyList<string>? skippedSteps = null,
        bool isMicaActive = false,
        bool isBackdropActive = false,
        bool isXamlIslandsActive = false,
        Exception? exception = null,
        IDisposable? lifetime = null)
    {
        Status = status;
        Messages = messages ?? Array.Empty<ExpandMessage>();
        Plan = plan;
        AppliedSteps = appliedSteps ?? Array.Empty<string>();
        SkippedSteps = skippedSteps ?? Array.Empty<string>();
        IsMicaActive = isMicaActive;
        IsBackdropActive = isBackdropActive;
        IsXamlIslandsActive = isXamlIslandsActive;
        Exception = exception;
        _lifetime = lifetime;
    }

    /// <inheritdoc />
    public ExpandStatus Status { get; }

    /// <inheritdoc />
    public bool Succeeded => Status is ExpandStatus.Success or ExpandStatus.Degraded;

    /// <inheritdoc />
    public IReadOnlyList<ExpandMessage> Messages { get; }

    /// <inheritdoc />
    public ExpandPlan? Plan { get; }

    /// <summary>Titles of the plan steps that actually ran.</summary>
    public IReadOnlyList<string> AppliedSteps { get; }

    /// <summary>Titles of requested steps that were skipped, with reasons in <see cref="Messages"/>.</summary>
    public IReadOnlyList<string> SkippedSteps { get; }

    /// <inheritdoc />
    public bool IsMicaActive { get; }

    /// <summary>True when any requested system backdrop was actually applied.</summary>
    public bool IsBackdropActive { get; }

    /// <summary>True when XAML Islands hosting was actually initialized.</summary>
    public bool IsXamlIslandsActive { get; }

    /// <summary>The exception behind a <see cref="ExpandStatus.Failed"/> result, if any.</summary>
    public Exception? Exception { get; }

    /// <summary>
    /// Throws when the expansion did not succeed. Handy in development;
    /// in production prefer checking <see cref="Status"/> and logging
    /// <see cref="Messages"/>.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">Status is Unsupported.</exception>
    /// <exception cref="InvalidOperationException">Status is Failed.</exception>
    public ExpandResult ThrowIfFailed()
    {
        switch (Status)
        {
            case ExpandStatus.Unsupported:
                throw new PlatformNotSupportedException(
                    "WinUI expansion requires Windows 10 1809 (build 17763) or later. " +
                    string.Join(" ", Messages.Select(m => m.Text)));
            case ExpandStatus.Failed:
                throw new InvalidOperationException(
                    "WinUI expansion failed. " +
                    string.Join(" ", Messages.Select(m => m.Text)), Exception);
            default:
                return this;
        }
    }

    /// <summary>Releases resources held for the expansion's lifetime, if any.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _lifetime?.Dispose();
    }

    public override string ToString() =>
        $"{Status}: {AppliedSteps.Count} applied, {SkippedSteps.Count} skipped" +
        (Messages.Count > 0 ? $"; {Messages[0].Text}" : string.Empty);
}
