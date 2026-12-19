using System.Runtime.InteropServices;

namespace WinUIExpand.Interop;

/// <summary>
/// The handful of Win32 entry points this library needs. Internal on purpose:
/// the public surface is the fluent API, not raw P/Invoke.
/// </summary>
internal static class NativeMethods
{
    // DwmSetWindowAttribute attribute ids (dwmapi.h).
    internal const int DwmwaUseImmersiveDarkMode = 20;      // 20H1+; 19 on 1809-1909
    internal const int DwmwaUseImmersiveDarkModeLegacy = 19;
    internal const int DwmwaSystemBackdropType = 38;        // Windows 11+

    // DWM_SYSTEMBACKDROP_TYPE values.
    internal const int DwmsbtAuto = 0;
    internal const int DwmsbtNone = 1;
    internal const int DwmsbtMainWindow = 2;       // Mica
    internal const int DwmsbtTransientWindow = 3;  // Acrylic
    internal const int DwmsbtTabbedWindow = 4;     // Mica Alt

    [DllImport("dwmapi.dll", SetLastError = true)]
    internal static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attribute, ref int value, int valueSize);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindow(IntPtr hwnd);

    /// <summary>
    /// RtlGetVersion reports the true OS version; Environment.OSVersion can
    /// be shimmed down by application compatibility settings, which would
    /// make capability detection lie. Returns the build number, or 0 on
    /// failure.
    /// </summary>
    internal static int GetTrueWindowsBuild()
    {
        try
        {
            var info = new RtlOsVersionInfoW
            {
                Size = (uint)Marshal.SizeOf<RtlOsVersionInfoW>(),
            };
            return RtlGetVersion(ref info) == 0 ? (int)info.BuildNumber : 0;
        }
        catch (DllNotFoundException)
        {
            return 0;
        }
        catch (EntryPointNotFoundException)
        {
            return 0;
        }
    }

    [DllImport("ntdll.dll")]
    private static extern int RtlGetVersion(ref RtlOsVersionInfoW versionInfo);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct RtlOsVersionInfoW
    {
        internal uint Size;
        internal uint MajorVersion;
        internal uint MinorVersion;
        internal uint BuildNumber;
        internal uint PlatformId;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        internal string ServicePack;
    }
}
