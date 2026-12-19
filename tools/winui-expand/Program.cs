using System.Text.Json;

namespace WinUIExpand.Cli;

/// <summary>
/// winui-expand CLI. Pure BCL logic, no Windows-only dependencies, so it
/// builds and runs on Linux/macOS/Windows alike.
///
///   winui-expand check [--build &lt;n&gt;] [--json]
///   winui-expand init &lt;path&gt; [--type wpf|winforms|win32]
///                                [--package-version &lt;v&gt;] [--dry-run] [--force]
///   winui-expand doctor [path] [--build &lt;n&gt;]
///
/// Exit codes: 0 = ok, 1 = check/doctor found the target unsupported or
/// misconfigured, 2 = usage error.
/// </summary>
internal static class Program
{
    private const string Version = "0.1.0";
    private const string DefaultPackageVersion = "0.1.0";

    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintHelp(Console.Out);
            return 2;
        }

        string command = args[0].ToLowerInvariant();
        string[] rest = args[1..];

        return command switch
        {
            "check" => RunCheck(rest),
            "init" => RunInit(rest),
            "doctor" => RunDoctor(rest),
            "help" or "-h" or "--help" => PrintHelpAndReturn(),
            "version" or "-v" or "--version" => PrintVersion(),
            _ => UsageError($"unknown command '{args[0]}'"),
        };
    }

    private static int RunCheck(string[] args)
    {
        int? build = null;
        bool json = false;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--json":
                    json = true;
                    break;
                case "--build" when i + 1 < args.Length &&
                                    int.TryParse(args[i + 1], out int parsed) && parsed > 0:
                    build = parsed;
                    i++;
                    break;
                default:
                    return UsageError($"check: unexpected argument '{args[i]}'");
            }
        }

        CapabilityReport report = build is int b
            ? CapabilityReport.ForBuild(b)
            : CapabilityReport.ForCurrentOs();

        if (json)
        {
            var payload = new
            {
                os = report.OsDescription,
                isWindows = report.IsWindows,
                build = report.Build,
                edition = report.WindowsEdition,
                supported = report.IsSupported,
                fluentTheme = report.SupportsFluentTheme,
                xamlIslands = report.SupportsXamlIslands,
                mica = report.SupportsMica,
                acrylicBackdrop = report.SupportsAcrylicBackdrop,
                micaAlt = report.SupportsMicaAlt,
                recommendedBackdrop = report.RecommendedBackdrop,
            };
            Console.WriteLine(JsonSerializer.Serialize(
                payload, new JsonSerializerOptions { WriteIndented = true }));
        }
        else
        {
            Console.WriteLine("WinUI Expand — capability check");
            Console.WriteLine();
            Console.WriteLine(report.Render());
        }

        return report.IsSupported ? 0 : 1;
    }

    private static int RunInit(string[] args)
    {
        string? path = null;
        ProjectKind? kindOverride = null;
        bool dryRun = false;
        bool force = false;
        string packageVersion = DefaultPackageVersion;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--dry-run":
                    dryRun = true;
                    break;
                case "--force":
                    force = true;
                    break;
                case "--type" when i + 1 < args.Length:
                    kindOverride = ParseKind(args[++i]);
                    if (kindOverride is null)
                    {
                        return UsageError("init: --type must be wpf, winforms or win32");
                    }

                    break;
                case "--package-version" when i + 1 < args.Length:
                    packageVersion = args[++i];
                    break;
                default:
                    if (args[i].StartsWith('-') || path is not null)
                    {
                        return UsageError($"init: unexpected argument '{args[i]}'");
                    }

                    path = args[i];
                    break;
            }
        }

        if (path is null)
        {
            return UsageError("init: missing <path>");
        }

        return Scaffolder.Run(
            new ScaffoldOptions(path, kindOverride, dryRun, force, packageVersion),
            Console.Out,
            Console.Error);
    }

    private static int RunDoctor(string[] args)
    {
        string? path = null;
        int? build = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--build" when i + 1 < args.Length &&
                                    int.TryParse(args[i + 1], out int parsed) && parsed > 0:
                    build = parsed;
                    i++;
                    break;
                default:
                    if (args[i].StartsWith('-') || path is not null)
                    {
                        return UsageError($"doctor: unexpected argument '{args[i]}'");
                    }

                    path = args[i];
                    break;
            }
        }

        return Doctor.Run(path, build, Console.Out);
    }

    private static ProjectKind? ParseKind(string value) => value.ToLowerInvariant() switch
    {
        "wpf" => ProjectKind.Wpf,
        "winforms" or "winform" or "forms" => ProjectKind.WinForms,
        "win32" or "native" => ProjectKind.Win32,
        _ => null,
    };

    private static int PrintVersion()
    {
        Console.WriteLine($"winui-expand {Version}");
        return 0;
    }

    private static int PrintHelpAndReturn()
    {
        PrintHelp(Console.Out);
        return 0;
    }

    private static int UsageError(string message)
    {
        Console.Error.WriteLine($"error: {message}");
        Console.Error.WriteLine("Run 'winui-expand help' for usage.");
        return 2;
    }

    private static void PrintHelp(TextWriter output)
    {
        output.WriteLine(
            """
            winui-expand — WinUI Expand CLI

            Usage:
              winui-expand check [--build <n>] [--json]
                  Print the capability report for this machine, or for a
                  hypothetical Windows build (e.g. --build 22621).
                  Exit code 0 when supported, 1 when not.

              winui-expand init <path> [--type wpf|winforms|win32]
                                       [--package-version <v>]
                                       [--dry-run] [--force]
                  Detect the project type at <path> (WPF / WinForms / Win32),
                  print the integration steps, and scaffold
                  WinUIExpandBootstrap.cs plus a package-reference snippet.
                  Never edits your project file. --dry-run writes nothing.

              winui-expand doctor [path] [--build <n>]
                  Diagnose the environment and, if <path> is given, the
                  project's WinUI Expand integration.

              winui-expand help | version

            Notes:
              WinUI Expand needs Windows 10 1809 (build 17763)+ for XAML
              Islands; Mica needs Windows 11. Existing controls are themed
              in place, not auto-converted. The CLI itself is pure logic
              and runs on any OS.
            """);
    }
}
