using System.Runtime.InteropServices;
using WinUIExpand;

namespace CapabilityCheck;

/// <summary>
/// Prints the WinUI Expand capability report for this machine, plus what a
/// few well-known Windows builds would support. Uses only the pure-logic
/// core (<c>WinUIExpand.Core</c>) — no WPF/WinForms/Win32 UI — so it builds
/// and runs anywhere and simply reports "unsupported" off Windows.
///
/// Usage:
///   CapabilityCheck                 report for the current OS + known builds
///   CapabilityCheck --build 22621   report for one hypothetical build
/// </summary>
internal static class Program
{
    // Windows builds worth knowing about:
    //   17763 = Windows 10 1809  (XAML Islands / WinUI Expand floor)
    //   19045 = Windows 10 22H2  (last Windows 10 feature release)
    //   22000 = Windows 11 21H2  (Mica + Acrylic system backdrops)
    //   22621 = Windows 11 22H2  (Mica Alt)
    private static readonly int[] KnownBuilds = { 17763, 19045, 22000, 22621 };

    private static int Main(string[] args)
    {
        if (args.Length == 1 && (args[0] is "-h" or "--help"))
        {
            Console.WriteLine("Usage: CapabilityCheck [--build <windows-build-number>]");
            return 0;
        }

        Console.WriteLine("WinUI Expand — capability check");
        Console.WriteLine($"OS: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
        Console.WriteLine();

        if (TryParseBuildArg(args, out int requestedBuild))
        {
            PrintReport($"Capability report for Windows build {requestedBuild}:",
                CapabilityDetector.Detect(requestedBuild));
            return 0;
        }

        if (args.Length != 0)
        {
            Console.Error.WriteLine(
                "Usage: CapabilityCheck [--build <windows-build-number>]");
            return 2;
        }

        // On Windows, feed the real build number in. (The Windows library's
        // WindowsCapabilityDetector.DetectCurrent() does this via RtlGetVersion,
        // which cannot be shimmed by compatibility settings the way
        // Environment.OSVersion can.) Off Windows there is no build to feed,
        // so Detect(0) reports Unsupported — honestly, not by crashing.
        bool isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        Capabilities current = isWindows
            ? CapabilityDetector.Detect(Environment.OSVersion.Version)
            : CapabilityDetector.Detect(0);

        PrintReport("Capability report for this machine:", current);
        Console.WriteLine();

        Console.WriteLine("For reference, by Windows build:");
        foreach (int build in KnownBuilds)
        {
            Capabilities capabilities = CapabilityDetector.Detect(build);
            Console.WriteLine($"  {capabilities.Description}");
        }

        return 0;
    }

    private static void PrintReport(string heading, Capabilities capabilities)
    {
        Console.WriteLine(heading);
        Console.WriteLine($"  {capabilities.Description}");
        Console.WriteLine($"  XAML Islands:     {YesNo(capabilities.SupportsXamlIslands)}");
        Console.WriteLine($"  Full WinUI 3:     {YesNo(capabilities.SupportsFullWinUI3)}");
        Console.WriteLine($"  Mica backdrop:    {YesNo(capabilities.SupportsMica)}");
        Console.WriteLine($"  Acrylic backdrop: {YesNo(capabilities.SupportsAcrylicBackdrop)}");
        Console.WriteLine($"  Mica Alt:         {YesNo(capabilities.SupportsMicaAlt)}");
        Console.WriteLine($"  Windows 11:       {YesNo(capabilities.IsWindows11)}");
    }

    private static string YesNo(bool value) => value ? "yes" : "no";

    private static bool TryParseBuildArg(string[] args, out int build)
    {
        build = 0;

        if (args.Length == 2 && args[0] == "--build")
        {
            return int.TryParse(args[1], out build) && build > 0;
        }

        if (args.Length == 1 && int.TryParse(args[0], out build))
        {
            return build > 0;
        }

        return false;
    }
}
