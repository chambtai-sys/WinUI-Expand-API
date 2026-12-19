namespace WinUIExpand.Cli;

internal sealed record ScaffoldOptions(
    string Path,
    ProjectKind? KindOverride,
    bool DryRun,
    bool Force,
    string PackageVersion);

/// <summary>
/// Implements <c>winui-expand init &lt;path&gt;</c>: detects the project type,
/// prints the integration steps, and writes two scaffold files into the
/// target folder — a package-reference snippet and a ready-to-call
/// <c>WinUIExpandBootstrap.cs</c>. It never edits the user's project file;
/// applying the snippet stays a deliberate, reviewable step.
/// </summary>
internal static class Scaffolder
{
    public const string BootstrapFileName = "WinUIExpandBootstrap.cs";
    public const string SnippetFileName = "WinUIExpand.PackageReference.snippet.xml";

    public static int Run(ScaffoldOptions options, TextWriter output, TextWriter error)
    {
        DetectedProject project = ProjectDetector.Detect(options.Path);
        ProjectKind kind = options.KindOverride ?? project.Kind;
        string directory = project.TargetDirectory;
        string ns = ProjectDetector.SanitizeNamespace(project.ProjectName);

        output.WriteLine($"Target:       {directory}");
        output.WriteLine($"Project:      {project.ProjectFile ?? "(none found)"}");
        output.WriteLine($"Detected:     {ProjectDetector.DisplayName(project.Kind)}" +
                         (options.KindOverride is null
                             ? string.Empty
                             : $" (overridden to {ProjectDetector.DisplayName(kind)})"));
        if (project.TargetFramework is not null)
        {
            output.WriteLine($"Framework:    {project.TargetFramework}");
        }

        foreach (string note in project.Notes)
        {
            output.WriteLine($"Note:         {note}");
        }

        output.WriteLine();
        output.WriteLine("Integration steps:");
        int step = 1;
        foreach (string line in StepsFor(kind, options.PackageVersion))
        {
            output.WriteLine($"  {step++}. {line}");
        }

        output.WriteLine();
        output.WriteLine(options.DryRun ? "Files that would be written:" : "Writing scaffold files:");

        var files = new (string Name, string Content)[]
        {
            (BootstrapFileName, BootstrapContent(kind, ns)),
            (SnippetFileName, SnippetContent(kind, options.PackageVersion)),
        };

        int written = 0;
        int skipped = 0;

        if (!options.DryRun)
        {
            try
            {
                Directory.CreateDirectory(directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error.WriteLine($"error: cannot create '{directory}': {ex.Message}");
                return 1;
            }
        }

        foreach ((string name, string content) in files)
        {
            string destination = Path.Combine(directory, name);
            bool exists = File.Exists(destination);

            if (exists && !options.Force)
            {
                output.WriteLine($"  skip  {name} (already exists; use --force to overwrite)");
                skipped++;
                continue;
            }

            if (options.DryRun)
            {
                output.WriteLine($"  would write  {name}{(exists ? " (overwrite)" : string.Empty)}");
                written++;
                continue;
            }

            try
            {
                File.WriteAllText(destination, content);
                output.WriteLine($"  wrote  {name}");
                written++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error.WriteLine($"error: cannot write '{destination}': {ex.Message}");
                return 1;
            }
        }

        output.WriteLine();
        if (options.DryRun)
        {
            output.WriteLine("Dry run only — nothing was written. Re-run without --dry-run to apply.");
        }
        else if (written == 0 && skipped > 0)
        {
            output.WriteLine("Nothing changed. Re-run with --force to regenerate the scaffold files.");
        }
        else
        {
            output.WriteLine(
                "Done. Next: paste the package reference from " +
                $"{SnippetFileName} into your project file, then call " +
                "WinUIExpandBootstrap.Apply(...) at startup. " +
                "Run 'winui-expand doctor' afterwards to verify the setup.");
        }

        return 0;
    }

    private static IEnumerable<string> StepsFor(ProjectKind kind, string packageVersion)
    {
        yield return $"Add the WinUIExpand {packageVersion} package reference " +
                     $"(see {SnippetFileName}) to your project file.";
        yield return kind switch
        {
            ProjectKind.Wpf =>
                "Make sure the project targets net8.0-windows10.0.17763.0 (or newer) with <UseWPF>true</UseWPF> and a real platform (x64/ARM64; WinUI has no AnyCPU).",
            ProjectKind.WinForms =>
                "Make sure the project targets net8.0-windows10.0.17763.0 (or newer) with <UseWindowsForms>true</UseWindowsForms> and a real platform (x64/ARM64; WinUI has no AnyCPU).",
            _ =>
                "Make sure the app runs on Windows 10 1809 (build 17763) or newer; " +
                "Mica additionally needs Windows 11.",
        };
        yield return kind switch
        {
            ProjectKind.Wpf =>
                "Call WinUIExpandBootstrap.Apply(this) from App.OnStartup, before showing the main window.",
            ProjectKind.WinForms =>
                "Call WinUIExpandBootstrap.Apply(this) from your main form's OnLoad (the form handle must exist).",
            _ =>
                "Call WinUIExpandBootstrap.Apply(hwnd) once your main window handle exists.",
        };
        yield return "Check the returned ExpandResult (e.g. IsMicaActive) and degrade " +
                     "gracefully where a capability is missing — existing controls are " +
                     "themed in place, not auto-converted to WinUI controls.";
        yield return "Run 'winui-expand check' on the target machine and " +
                     "'winui-expand doctor <path>' here to verify.";
    }

    private static string SnippetContent(ProjectKind kind, string packageVersion)
    {
        string frameworkHint = kind switch
        {
            ProjectKind.Wpf =>
                "  <!-- WPF projects also need: <TargetFramework>net8.0-windows10.0.17763.0</TargetFramework> and <UseWPF>true</UseWPF> -->",
            ProjectKind.WinForms =>
                "  <!-- WinForms projects also need: <TargetFramework>net8.0-windows10.0.17763.0</TargetFramework> and <UseWindowsForms>true</UseWindowsForms> -->",
            _ =>
                "  <!-- Win32 targets need Windows 10 1809 (build 17763)+; Mica needs Windows 11. -->",
        };

        return
            "<!-- WinUI Expand package reference.\n" +
            "     Paste this ItemGroup into your .csproj (inside <Project>), then delete\n" +
            "     this snippet file. Generated by: winui-expand init -->\n" +
            frameworkHint + "\n" +
            "  <ItemGroup>\n" +
            $"    <PackageReference Include=\"WinUIExpand\" Version=\"{packageVersion}\" />\n" +
            "  </ItemGroup>\n";
    }

    private static string BootstrapContent(ProjectKind kind, string ns)
    {
        // Templates use __NAMESPACE__ as a placeholder so the generated code
        // can stay verbatim and readable here.
        string template = kind switch
        {
            ProjectKind.Wpf => WpfTemplate,
            ProjectKind.WinForms => WinFormsTemplate,
            _ => Win32Template,
        };

        return template.Replace("__NAMESPACE__", ns, StringComparison.Ordinal);
    }

    // The entry-point type and its namespace share the name "WinUIExpand", so
    // generated code aliases it to keep the call unambiguous. The canonical
    // chain is shown in each template's comment.
    private const string WpfTemplate = @"using System.Windows;
using WinUIExpand;

// The entry-point type and its namespace share the name ""WinUIExpand"", so an
// alias keeps the call unambiguous. The canonical chain it stands for is:
//   WinUIExpand.For(app).UseFluentTheme(ThemeMode.System)
//              .AddXamlIslands().WithMicaBackdrop().Expand()
using Expand = WinUIExpand.WinUIExpand;

namespace __NAMESPACE__;

/// <summary>WinUI Expand bootstrap, generated by 'winui-expand init'.</summary>
internal static class WinUIExpandBootstrap
{
    /// <summary>
    /// Call from App.OnStartup, before showing the main window:
    /// <code>ExpandResult result = WinUIExpandBootstrap.Apply(this);</code>
    /// Check the result (e.g. IsMicaActive) and degrade gracefully where a
    /// capability is missing.
    /// </summary>
    public static ExpandResult Apply(Application app)
    {
        return Expand.For(app)
            .UseFluentTheme(ThemeMode.System) // Light / Dark / System
            .AddXamlIslands()
            .WithMicaBackdrop()               // BackdropKind.Mica; Acrylic/None are the alternatives
            .Expand();
    }
}
";

    private const string WinFormsTemplate = @"using System.Windows.Forms;
using WinUIExpand;

// The entry-point type and its namespace share the name ""WinUIExpand"", so an
// alias keeps the call unambiguous. The canonical chain it stands for is:
//   WinUIExpand.For(hwnd).UseFluentTheme(ThemeMode.System)
//              .AddXamlIslands().WithMicaBackdrop().Expand()
using Expand = WinUIExpand.WinUIExpand;

namespace __NAMESPACE__;

/// <summary>WinUI Expand bootstrap, generated by 'winui-expand init'.</summary>
internal static class WinUIExpandBootstrap
{
    /// <summary>
    /// Call from your main form's OnLoad, once the form handle exists:
    /// <code>ExpandResult result = WinUIExpandBootstrap.Apply(this);</code>
    /// Check the result (e.g. IsMicaActive) and degrade gracefully where a
    /// capability is missing. Existing controls are themed in place, not
    /// auto-converted to WinUI controls.
    /// </summary>
    public static ExpandResult Apply(Form form)
    {
        return Expand.For(form.Handle)
            .UseFluentTheme(ThemeMode.System) // Light / Dark / System
            .AddXamlIslands()
            .WithMicaBackdrop()               // BackdropKind.Mica; Acrylic/None are the alternatives
            .Expand();
    }
}
";

    private const string Win32Template = @"using System;
using WinUIExpand;

// The entry-point type and its namespace share the name ""WinUIExpand"", so an
// alias keeps the call unambiguous. The canonical chain it stands for is:
//   WinUIExpand.For(hwnd).UseFluentTheme(ThemeMode.System)
//              .AddXamlIslands().WithMicaBackdrop().Expand()
using Expand = WinUIExpand.WinUIExpand;

namespace __NAMESPACE__;

/// <summary>WinUI Expand bootstrap, generated by 'winui-expand init'.</summary>
internal static class WinUIExpandBootstrap
{
    /// <summary>
    /// Call once your main window handle exists:
    /// <code>ExpandResult result = WinUIExpandBootstrap.Apply(hwnd);</code>
    /// Check the result (e.g. IsMicaActive) and degrade gracefully where a
    /// capability is missing. Requires Windows 10 1809 (build 17763)+;
    /// Mica additionally needs Windows 11.
    /// </summary>
    public static ExpandResult Apply(IntPtr hwnd)
    {
        return Expand.For(hwnd)
            .UseFluentTheme(ThemeMode.System) // Light / Dark / System
            .AddXamlIslands()
            .WithMicaBackdrop()               // BackdropKind.Mica; Acrylic/None are the alternatives
            .Expand();
    }
}
";
}
