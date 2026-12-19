using System.Runtime.InteropServices;

namespace WinUIExpand.Cli;

/// <summary>
/// Implements <c>winui-expand doctor [path]</c>: environment checks plus,
/// when a path is given, integration checks for that project. Pure logic —
/// no Windows-only APIs — so it runs anywhere. Exit code 0 means no FAILs
/// (warnings are allowed), 1 means at least one FAIL.
/// </summary>
internal static class Doctor
{
    private enum Status
    {
        Pass,
        Warn,
        Fail,
    }

    public static int Run(string? path, int? buildOverride, TextWriter output)
    {
        var checks = new List<(Status Status, string Message)>();

        // ----- Environment -----
        CapabilityReport report = buildOverride is int build
            ? CapabilityReport.ForBuild(build)
            : CapabilityReport.ForCurrentOs();

        if (report.IsSupported)
        {
            checks.Add((Status.Pass,
                $"{report.WindowsEdition} (build {report.Build}) meets the " +
                $"Windows 10 1809 / build {CapabilityReport.MinBuild} floor."));
        }
        else if (!report.IsWindows)
        {
            checks.Add((Status.Fail,
                $"This machine is not Windows ({report.OsDescription}). " +
                "WinUI Expand apps must run on Windows; the CLI itself works anywhere."));
        }
        else
        {
            checks.Add((Status.Fail,
                $"{report.WindowsEdition} (build {report.Build}) is below the " +
                $"Windows 10 1809 / build {CapabilityReport.MinBuild} floor for XAML Islands."));
        }

        if (report.SupportsMica)
        {
            checks.Add((Status.Pass, "Mica backdrop is available (Windows 11)."));
        }
        else if (report.IsSupported)
        {
            checks.Add((Status.Warn,
                "Mica backdrop is unavailable (needs Windows 11); expansion will " +
                "degrade gracefully — check IsMicaActive on the ExpandResult."));
        }

        string? dotnet = FindOnPath(RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? "dotnet.exe"
            : "dotnet");
        checks.Add(dotnet is not null
            ? (Status.Pass, $".NET SDK host found: {dotnet}")
            : (Status.Warn, "No 'dotnet' found on PATH; building the app needs the .NET 8 SDK."));

        // ----- Project (optional) -----
        if (path is not null)
        {
            AddProjectChecks(path, checks);
        }

        output.WriteLine("winui-expand doctor");
        output.WriteLine();
        foreach ((Status status, string message) in checks)
        {
            output.WriteLine($"  [{Label(status)}] {message}");
        }

        int fails = checks.Count(c => c.Status == Status.Fail);
        int warns = checks.Count(c => c.Status == Status.Warn);
        output.WriteLine();
        output.WriteLine(fails == 0
            ? $"Result: OK ({warns} warning{(warns == 1 ? string.Empty : "s")})."
            : $"Result: {fails} problem{(fails == 1 ? string.Empty : "s")} found " +
              $"({warns} warning{(warns == 1 ? string.Empty : "s")}).");

        return fails == 0 ? 0 : 1;
    }

    private static void AddProjectChecks(
        string path, List<(Status Status, string Message)> checks)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            checks.Add((Status.Fail, $"Path does not exist: {Path.GetFullPath(path)}"));
            return;
        }

        DetectedProject project = ProjectDetector.Detect(path);

        foreach (string note in project.Notes)
        {
            checks.Add((Status.Warn, note));
        }

        if (project.ProjectFile is null)
        {
            checks.Add((Status.Warn,
                "No project file found. Run 'winui-expand init <path>' to scaffold " +
                "the integration, or pass the project folder/file explicitly."));
        }
        else
        {
            checks.Add((Status.Pass,
                $"Project: {Path.GetFileName(project.ProjectFile)} " +
                $"({ProjectDetector.DisplayName(project.Kind)}" +
                (project.TargetFramework is null ? string.Empty : $", {project.TargetFramework}") +
                ")"));
        }

        if (project.Kind is ProjectKind.Wpf or ProjectKind.WinForms)
        {
            bool windowsTfm = project.TargetFramework is not null &&
                project.TargetFramework.Contains("-windows", StringComparison.OrdinalIgnoreCase);
            checks.Add(windowsTfm
                ? (Status.Pass, "Target framework is a Windows TFM, as WPF/WinForms require.")
                : (Status.Fail,
                    "Target framework is not a Windows TFM. WPF/WinForms projects need " +
                    "e.g. <TargetFramework>net8.0-windows10.0.17763.0</TargetFramework>."));
        }

        if (project.ProjectFile is not null &&
            project.ProjectFile.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            checks.Add(project.HasWinUIExpandPackage
                ? (Status.Pass, "WinUIExpand package reference found in the project file.")
                : (Status.Fail,
                    "No WinUIExpand package reference in the project file. Run " +
                    "'winui-expand init <path>' and paste the generated snippet in."));
        }

        string bootstrap = Path.Combine(project.TargetDirectory, Scaffolder.BootstrapFileName);
        checks.Add(File.Exists(bootstrap)
            ? (Status.Pass, $"{Scaffolder.BootstrapFileName} is present.")
            : (Status.Warn,
                $"{Scaffolder.BootstrapFileName} not found. It is optional, but " +
                "'winui-expand init <path>' generates a ready-to-call one."));

        string snippet = Path.Combine(project.TargetDirectory, Scaffolder.SnippetFileName);
        if (File.Exists(snippet) && !project.HasWinUIExpandPackage)
        {
            checks.Add((Status.Warn,
                $"{Scaffolder.SnippetFileName} is still present and the package " +
                "reference is not in the project yet — paste it in, then delete the snippet."));
        }
    }

    private static string? FindOnPath(string fileName)
    {
        string? pathVariable = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(pathVariable))
        {
            return null;
        }

        foreach (string directory in pathVariable.Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                continue;
            }

            string candidate = Path.Combine(directory.Trim(), fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string Label(Status status) => status switch
    {
        Status.Pass => "PASS",
        Status.Warn => "WARN",
        _ => "FAIL",
    };
}
