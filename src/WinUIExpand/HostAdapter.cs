using System.Reflection;

namespace WinUIExpand;

/// <summary>
/// Recognizes host objects (WPF Application, WinForms Form/Control, WinUI 3
/// Application, raw HWND) without taking compile-time references to WPF or
/// WinForms — referencing those frameworks here would force every consumer
/// to carry them. Detection is by type name + reflection, guarded so a
/// surprise shape degrades to "unknown host" instead of throwing.
/// </summary>
internal static class HostAdapter
{
    internal sealed record HostInfo(HostKind Kind, IntPtr Hwnd, string? Note);

    internal static HostInfo Resolve(object? host)
    {
        switch (host)
        {
            case null:
                return new HostInfo(HostKind.Unknown, IntPtr.Zero, null);
            case IntPtr hwnd:
                return new HostInfo(HostKind.Win32, hwnd, null);
            case Microsoft.UI.Xaml.Application:
                return new HostInfo(HostKind.WinUI3, IntPtr.Zero,
                    "WinUI 3 application host; theming applies at the application level.");
        }

        var type = host.GetType();
        var fullName = type.FullName ?? string.Empty;

        try
        {
            if (fullName == "System.Windows.Application" ||
                IsDerivedFrom(type, "System.Windows.Application"))
            {
                return ResolveWpfApplication(host, type);
            }

            if (fullName.StartsWith("System.Windows.Forms.", StringComparison.Ordinal) ||
                IsDerivedFrom(type, "System.Windows.Forms.Control"))
            {
                var handle = GetHandleProperty(host, type);
                return new HostInfo(HostKind.WinForms, handle,
                    handle == IntPtr.Zero
                        ? "WinForms host has no window handle yet (form not created/shown); " +
                          "backdrop and title-bar steps need a handle — call Expand() after " +
                          "the form is shown, or use ForWindow(form.Handle)."
                        : null);
            }

            // Generic fallback: anything exposing a public IntPtr Handle.
            var genericHandle = GetHandleProperty(host, type);
            if (genericHandle != IntPtr.Zero)
            {
                return new HostInfo(HostKind.Unknown, genericHandle,
                    $"Host type '{fullName}' is not a recognized WPF/WinForms/WinUI app; " +
                    "using its Handle property as the host window.");
            }
        }
        catch (Exception ex)
        {
            return new HostInfo(HostKind.Unknown, IntPtr.Zero,
                $"Could not inspect host type '{fullName}': {ex.Message}");
        }

        return new HostInfo(HostKind.Unknown, IntPtr.Zero,
            $"Host type '{fullName}' is not recognized. Pass a WPF Application, a " +
            "WinForms Form, or a window handle via ForWindow(hwnd).");
    }

    private static HostInfo ResolveWpfApplication(object host, Type type)
    {
        var mainWindow = type.GetProperty("MainWindow")?.GetValue(host);
        if (mainWindow is null)
        {
            return new HostInfo(HostKind.Wpf, IntPtr.Zero,
                "WPF application has no MainWindow yet; backdrop and title-bar steps " +
                "need a window handle — call Expand() after the main window exists, " +
                "or use ForWindow(new WindowInteropHelper(window).Handle).");
        }

        // System.Windows.Interop.WindowInteropHelper(window).Handle, via
        // reflection so this library needs no WPF reference.
        var helperType = mainWindow.GetType().Assembly
            .GetType("System.Windows.Interop.WindowInteropHelper");
        var helper = helperType is null
            ? null
            : Activator.CreateInstance(helperType, mainWindow);
        var handle = helper is null
            ? IntPtr.Zero
            : GetHandleProperty(helper, helper.GetType());

        return new HostInfo(HostKind.Wpf, handle,
            handle == IntPtr.Zero
                ? "Could not obtain the WPF main window handle; backdrop and " +
                  "title-bar steps will be skipped."
                : null);
    }

    private static IntPtr GetHandleProperty(object instance, Type type)
    {
        var property = type.GetProperty("Handle", BindingFlags.Public | BindingFlags.Instance);
        return property?.GetValue(instance) is IntPtr handle ? handle : IntPtr.Zero;
    }

    private static bool IsDerivedFrom(Type type, string baseFullName)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.FullName == baseFullName)
            {
                return true;
            }
        }

        return false;
    }
}
