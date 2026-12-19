using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Windows.Graphics;

namespace WinUIExpand;

/// <summary>
/// Hosts one WinUI control tree ("XAML Island") inside an existing Win32,
/// WPF or WinForms window via <see cref="DesktopWindowXamlSource"/>.
///
/// Honest scope: an island hosts WinUI content <em>you</em> create. It does
/// not convert the host app's existing controls, and it cannot be injected
/// into a closed/third-party app — the host must be an app you own, rebuild,
/// and run on Windows 10 1809+ with the Windows App SDK runtime available.
///
/// Threading: create and use islands on the host window's UI thread, which
/// must pump messages. Dispose the host when the parent window closes.
/// </summary>
public sealed class XamlIslandHost : IDisposable
{
    // WindowsXamlManager must stay alive for the thread's islands to work;
    // one per thread, kept for the process lifetime once initialized.
    [ThreadStatic]
    private static WindowsXamlManager? _threadManager;

    // Theme/accent recorded by Expand() for this thread; new islands
    // inherit them so the fluent chain actually themes hosted content.
    [ThreadStatic]
    private static ThemeMode? _threadDefaultTheme;

    [ThreadStatic]
    private static AccentColor? _threadDefaultAccent;

    internal static void SetThreadDefaults(ThemeMode theme, AccentColor? accent)
    {
        _threadDefaultTheme = theme;
        _threadDefaultAccent = accent;
    }

    private DesktopWindowXamlSource? _source;
    private ThemeMode _theme = ThemeMode.System;
    private AccentColor? _accent;
    private bool _disposed;

    private XamlIslandHost(IntPtr parentHwnd)
    {
        ParentHwnd = parentHwnd;
    }

    /// <summary>The host window this island is attached to.</summary>
    public IntPtr ParentHwnd { get; }

    /// <summary>The hosted WinUI content, if set.</summary>
    public UIElement? Content => _source?.Content;

    /// <summary>
    /// Initializes the Windows XAML manager for the current thread. Called
    /// automatically by <see cref="Attach"/> and by <c>Expand()</c> when
    /// islands are enabled; call it yourself only to control timing.
    /// Returns false with a reason instead of throwing.
    /// </summary>
    public static bool TryInitializeForCurrentThread(out string? error)
    {
        error = null;
        if (_threadManager is not null)
        {
            return true;
        }

        if (!OperatingSystem.IsWindows())
        {
            error = "XAML Islands require Windows 10 1809 or later.";
            return false;
        }

        try
        {
            _threadManager = WindowsXamlManager.InitializeForCurrentThread();
            return true;
        }
        catch (COMException ex)
        {
            error = "WindowsXamlManager.InitializeForCurrentThread failed " +
                    $"(HRESULT 0x{ex.HResult:X8}). Common causes: not called on a UI " +
                    "thread with a message loop, or the Windows App SDK runtime is " +
                    "not available to this app (package it, deploy self-contained, " +
                    "or bootstrap the runtime before expanding).";
            return false;
        }
        catch (Exception ex)
        {
            error = $"XAML Islands initialization failed: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Attaches a new island to <paramref name="parentHwnd"/>. The island
    /// starts empty and unsized: call <see cref="SetContent"/> and
    /// <see cref="Resize"/> (typically from the host's layout/size handler).
    /// </summary>
    /// <exception cref="ArgumentException">The handle is zero.</exception>
    /// <exception cref="InvalidOperationException">
    /// Islands could not be initialized on this thread; the message says why.
    /// </exception>
    public static XamlIslandHost Attach(IntPtr parentHwnd)
    {
        if (parentHwnd == IntPtr.Zero)
        {
            throw new ArgumentException(
                "A valid parent window handle is required to host a XAML Island.",
                nameof(parentHwnd));
        }

        if (!TryInitializeForCurrentThread(out var error))
        {
            throw new InvalidOperationException(error);
        }

        var host = new XamlIslandHost(parentHwnd)
        {
            _theme = _threadDefaultTheme ?? ThemeMode.System,
            _accent = _threadDefaultAccent,
        };
        host._source = new DesktopWindowXamlSource();
        host._source.Initialize(Win32Interop.GetWindowIdFromWindow(parentHwnd));
        return host;
    }

    /// <summary>Sets (or replaces) the hosted WinUI content and themes it.</summary>
    public void SetContent(UIElement? content)
    {
        ThrowIfDisposed();
        if (_source is null)
        {
            throw new InvalidOperationException("This island host is not attached.");
        }

        _source.Content = content;
        ApplyThemeToContent();
    }

    /// <summary>
    /// Sets the Fluent theme/accent for the hosted content. Remembered and
    /// re-applied when content is replaced.
    /// </summary>
    public void SetTheme(ThemeMode theme, AccentColor? accent = null)
    {
        ThrowIfDisposed();
        _theme = theme;
        _accent = accent;
        ApplyThemeToContent();
    }

    /// <summary>Positions/sizes the island inside its parent window, in pixels.</summary>
    public void Resize(int x, int y, int width, int height)
    {
        ThrowIfDisposed();
        _source?.SiteBridge?.MoveAndResize(
            new RectInt32(x, y, Math.Max(0, width), Math.Max(0, height)));
    }

    /// <summary>Shows the island.</summary>
    public void Show()
    {
        ThrowIfDisposed();
        _source?.SiteBridge?.Show();
    }

    /// <summary>Hides the island without destroying it.</summary>
    public void Hide()
    {
        ThrowIfDisposed();
        _source?.SiteBridge?.Hide();
    }

    /// <summary>Destroys the island. The parent window is unaffected.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _source?.Dispose();
        _source = null;
    }

    private void ApplyThemeToContent()
    {
        if (_source?.Content is FrameworkElement element)
        {
            FluentTheme.Apply(element, _theme, _accent);
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(XamlIslandHost));
        }
    }
}
