using System.Text;

namespace WinUIExpand.Cli;

internal enum ProjectKind
{
    Wpf,
    WinForms,
    Win32,
    Unknown,
}

internal sealed record DetectedProject(
    ProjectKind Kind,
    string TargetDirectory,
    string? ProjectFile,
    string ProjectName,
    string? TargetFramework,
    bool HasWinUIExpandPackage,
    IReadOnlyList<string> Notes);

/// <summary>
/// Sniffs a path for a WPF / WinForms / Win32 project. Pure text inspection —
/// no MSBuild evaluation — so it works identically on every OS.
/// </summary>
internal static class ProjectDetector
{
    public static DetectedProject Detect(string path)
    {
        string fullPath = Path.GetFullPath(path);
        var notes = new List<string>();

        string directory;
        string? projectFile = null;

        if (File.Exists(fullPath) &&
            (fullPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
             fullPath.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase)))
        {
            projectFile = fullPath;
            directory = Path.GetDirectoryName(fullPath) ?? fullPath;
        }
        else
        {
            directory = fullPath;
            projectFile = FindProjectFile(directory, notes);
        }

        if (projectFile is null)
        {
            notes.Add("No .csproj/.vcxproj found; treating this as a generic Win32 target.");
            return new DetectedProject(
                ProjectKind.Unknown,
                directory,
                ProjectFile: null,
                ProjectName: new DirectoryInfo(directory).Name,
                TargetFramework: null,
                HasWinUIExpandPackage: false,
                notes);
        }

        string projectName = Path.GetFileNameWithoutExtension(projectFile);

        if (projectFile.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase))
        {
            return new DetectedProject(
                ProjectKind.Win32, directory, projectFile, projectName,
                TargetFramework: null, HasWinUIExpandPackage: false, notes);
        }

        string text = SafeReadAllText(projectFile);
        ProjectKind kind = ClassifyCsproj(text);
        string? targetFramework = ExtractTargetFramework(text);
        bool hasPackage =
            ContainsIgnoreCase(text, "PackageReference") &&
            ContainsIgnoreCase(text, "WinUIExpand");

        return new DetectedProject(
            kind, directory, projectFile, projectName,
            targetFramework, hasPackage, notes);
    }

    /// <summary>Turns a project name into a usable C# namespace identifier.</summary>
    public static string SanitizeNamespace(string name)
    {
        var sb = new StringBuilder();
        foreach (char c in name)
        {
            sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '.' ? c : '_');
        }

        string result = sb.ToString().Trim('.', '_');
        if (result.Length == 0 || char.IsDigit(result[0]))
        {
            result = "YourApp" + (result.Length == 0 ? string.Empty : "_" + result);
        }

        return result;
    }

    public static string DisplayName(ProjectKind kind) => kind switch
    {
        ProjectKind.Wpf => "WPF",
        ProjectKind.WinForms => "WinForms",
        ProjectKind.Win32 => "Win32",
        _ => "unknown (no project file)",
    };

    private static ProjectKind ClassifyCsproj(string text)
    {
        bool isWpf =
            ContainsIgnoreCase(text, "<UseWPF>true") ||
            ContainsIgnoreCase(text, "PresentationFramework");
        bool isWinForms =
            ContainsIgnoreCase(text, "<UseWindowsForms>true") ||
            ContainsIgnoreCase(text, "System.Windows.Forms");

        if (isWpf)
        {
            return ProjectKind.Wpf;
        }

        if (isWinForms)
        {
            return ProjectKind.WinForms;
        }

        // A WindowsDesktop SDK project with neither flag, or any other
        // project, is integrated through the HWND entry point.
        return ProjectKind.Win32;
    }

    private static string? ExtractTargetFramework(string text)
    {
        foreach (string tag in new[] { "TargetFramework", "TargetFrameworks" })
        {
            string open = $"<{tag}>";
            int start = text.IndexOf(open, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                continue;
            }

            start += open.Length;
            int end = text.IndexOf('<', start);
            if (end <= start)
            {
                continue;
            }

            string value = text[start..end].Trim();
            // For multi-targeting, report the first framework.
            int separator = value.IndexOf(';');
            return separator >= 0 ? value[..separator].Trim() : value;
        }

        return null;
    }

    private static string? FindProjectFile(string directory, List<string> notes)
    {
        if (!Directory.Exists(directory))
        {
            return null;
        }

        List<string> topLevel = ListProjectFiles(directory);
        if (topLevel.Count > 0)
        {
            if (topLevel.Count > 1)
            {
                notes.Add(
                    $"Found {topLevel.Count} project files; using " +
                    $"{Path.GetFileName(topLevel[0])}. Pass a project file path to pick another.");
            }

            return topLevel[0];
        }

        // Search subdirectories, skipping build output and VCS folders.
        var pending = new Stack<string>();
        pending.Push(directory);
        var found = new List<string>();

        while (pending.Count > 0)
        {
            string current = pending.Pop();
            if (!string.Equals(current, directory, StringComparison.Ordinal))
            {
                found.AddRange(ListProjectFiles(current));
            }

            foreach (string sub in SafeGetDirectories(current))
            {
                string name = Path.GetFileName(sub);
                if (name is "bin" or "obj" or ".git" or ".vs" or "node_modules")
                {
                    continue;
                }

                pending.Push(sub);
            }
        }

        found.Sort(StringComparer.OrdinalIgnoreCase);
        if (found.Count > 1)
        {
            notes.Add(
                $"Found {found.Count} project files below this folder; using " +
                $"{Path.GetFileName(found[0])}. Pass a project file path to pick another.");
        }

        return found.Count > 0 ? found[0] : null;
    }

    private static List<string> ListProjectFiles(string directory)
    {
        var files = new List<string>();
        try
        {
            files.AddRange(Directory.GetFiles(directory, "*.csproj"));
            files.AddRange(Directory.GetFiles(directory, "*.vcxproj"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Unreadable folder: treat as "no project here", doctor reports it.
        }

        files.Sort(StringComparer.OrdinalIgnoreCase);
        return files;
    }

    private static IEnumerable<string> SafeGetDirectories(string directory)
    {
        try
        {
            return Directory.GetDirectories(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }

    private static string SafeReadAllText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    private static bool ContainsIgnoreCase(string text, string value) =>
        text.Contains(value, StringComparison.OrdinalIgnoreCase);
}
