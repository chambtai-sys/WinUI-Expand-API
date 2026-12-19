using WinUIExpand.Interop;

namespace WinUIExpand;

/// <summary>
/// Reads the real Windows build on this machine and classifies it with the
/// pure logic in <see cref="CapabilityDetector"/>. This is the only place
/// that asks the OS; everything downstream works from the build number.
/// </summary>
public static class WindowsCapabilityDetector
{
    /// <summary>
    /// The true Windows build number (via <c>RtlGetVersion</c>, immune to
    /// compatibility shims), falling back to <c>Environment.OSVersion</c>.
    /// 0 when not running on Windows.
    /// </summary>
    public static int CurrentBuild
    {
        get
        {
            if (!OperatingSystem.IsWindows())
            {
                return 0;
            }

            var build = NativeMethods.GetTrueWindowsBuild();
            return build > 0 ? build : Environment.OSVersion.Version.Build;
        }
    }

    /// <summary>Capabilities of the Windows build this process is running on.</summary>
    public static Capabilities DetectCurrent() => CapabilityDetector.Detect(CurrentBuild);
}
