namespace WinUIExpand.Interop;

/// <summary>
/// Applies DWM window attributes (system backdrop, immersive dark title bar)
/// with HRESULT checking. Every failure is reported, never swallowed
/// silently and never thrown across the fluent API unless the caller asked
/// for <see cref="FallbackMode.Throw"/>.
/// </summary>
internal static class DwmBackdrop
{
    /// <summary>
    /// Sets the window's system backdrop. Caller must have already checked
    /// the build supports it (see <see cref="Capabilities.SupportsBackdrop"/>);
    /// DWM on older builds rejects the attribute, which is reported here.
    /// </summary>
    internal static bool TryApplyBackdrop(IntPtr hwnd, BackdropKind backdrop, out string? error)
    {
        error = null;
        if (hwnd == IntPtr.Zero)
        {
            error = "No host window handle is available, so no backdrop can be applied. " +
                    "Pass a window handle via ForWindow(hwnd) or a host with a main window.";
            return false;
        }

        if (!NativeMethods.IsWindow(hwnd))
        {
            error = $"Window handle 0x{hwnd:X} is not a valid window.";
            return false;
        }

        var value = backdrop switch
        {
            BackdropKind.None => NativeMethods.DwmsbtNone,
            BackdropKind.Mica => NativeMethods.DwmsbtMainWindow,
            BackdropKind.Acrylic => NativeMethods.DwmsbtTransientWindow,
            BackdropKind.MicaAlt => NativeMethods.DwmsbtTabbedWindow,
            _ => NativeMethods.DwmsbtAuto,
        };

        var hr = NativeMethods.DwmSetWindowAttribute(
            hwnd, NativeMethods.DwmwaSystemBackdropType, ref value, sizeof(int));
        if (hr != 0)
        {
            error = $"DwmSetWindowAttribute(DWMWA_SYSTEMBACKDROP_TYPE={backdrop}) " +
                    $"failed with HRESULT 0x{hr:X8}. The window keeps its normal background.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Asks DWM for an immersive dark (or light) title bar. The attribute id
    /// changed at 20H1 (build 18985): 19 before, 20 after; try the right one
    /// first and fall back to the other.
    /// </summary>
    internal static bool TrySetDarkModeTitleBar(
        IntPtr hwnd, bool dark, int buildNumber, out string? error)
    {
        error = null;
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd))
        {
            error = "No valid host window handle, so the title bar theme was not changed.";
            return false;
        }

        var value = dark ? 1 : 0;
        var primary = buildNumber >= 18985
            ? NativeMethods.DwmwaUseImmersiveDarkMode
            : NativeMethods.DwmwaUseImmersiveDarkModeLegacy;
        var secondary = primary == NativeMethods.DwmwaUseImmersiveDarkMode
            ? NativeMethods.DwmwaUseImmersiveDarkModeLegacy
            : NativeMethods.DwmwaUseImmersiveDarkMode;

        var hr = NativeMethods.DwmSetWindowAttribute(hwnd, primary, ref value, sizeof(int));
        if (hr != 0)
        {
            hr = NativeMethods.DwmSetWindowAttribute(hwnd, secondary, ref value, sizeof(int));
        }

        if (hr != 0)
        {
            error = $"DwmSetWindowAttribute(DWMWA_USE_IMMERSIVE_DARK_MODE) failed " +
                    $"with HRESULT 0x{hr:X8}. The title bar keeps its current theme.";
            return false;
        }

        return true;
    }
}
