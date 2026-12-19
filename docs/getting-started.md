# Getting Started

WinUI Expand API modernizes an existing Win32, WPF, or WinForms app you own —
Fluent theme, XAML Islands-hosted WinUI controls, and Mica/Acrylic backdrops —
through one fluent call chain. No rewrite, no binary patching.

## Prerequisites

| Requirement | Minimum | Notes |
| --- | --- | --- |
| Windows | 10 version **1809** | Floor for XAML Islands. Below this, `Expand()` throws a clear `PlatformNotSupportedException`. |
| Windows for Mica / full WinUI 3 | **11** (22H2+ recommended) | On Windows 10, Mica requests degrade to a solid Fluent surface or Acrylic. |
| .NET | 8 (net8.0 core, net8.0-windows library) | WPF/WinForms hosts target modern .NET on Windows. |
| Source access | Required | You must be able to reference the library, rebuild, and redistribute your app. Closed/third-party apps cannot be converted. |
| Packaging | Unpackaged OK for core scenarios | Some Windows App SDK features prefer MSIX or a sparse package; see the migration guide. |

Run the doctor CLI (under `tools/`) to check your machine and project against
these floors before you start:

```powershell
winui-expand doctor
```

## Install

> Alpha note: until the NuGet package is published, reference the projects from
> source (`src/`) or use a local package feed. Package names below are the
> intended published IDs.

```powershell
# Core + your host adapter
dotnet add package WinUIExpand
dotnet add package WinUIExpand        # WPF, WinForms and Win32 hosts
dotnet add package WinUIExpand   # WinForms apps
dotnet add package WinUIExpand      # Win32 host interop
```

Or scaffold the bootstrap automatically:

```powershell
winui-expand init
```

## Your first expansion

### WPF

```csharp
// App.xaml.cs
using System.Windows;
using WinUIExpand;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        WinUIExpand.For(this)
            .UseFluentTheme(ThemeMode.System)
            .AddXamlIslands()
            .WithMicaBackdrop()
            .Expand();

        new MainWindow().Show();
    }
}
```

### WinForms

```csharp
// Program.cs
using System.Windows.Forms;
using WinUIExpand;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var mainForm = new MainForm();

        WinUIExpand.For(mainForm)
            .UseFluentTheme(ThemeMode.System)
            .AddXamlIslands()
            .WithMicaBackdrop()
            .Expand();

        Application.Run(mainForm);
    }
}
```

### Win32

```csharp
WinUIExpand.ForWindow(hwnd)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
```

Call `Expand()` once, early, on the UI thread, before showing the main window.
It returns an `IWinUIExpansion` handle — keep it for the app's lifetime and
dispose it on shutdown (or let process exit clean up).

## Verify it worked

1. Launch the app on Windows 11: the main window should show the Mica backdrop
   and follow your system light/dark setting.
2. Toggle Windows dark mode: hosted content should follow without a restart
   (`ThemeMode.System`).
3. On Windows 10 1809+: no Mica, but theming and Islands still work; the
   backdrop degrades to a solid Fluent surface. That is correct behavior, not
   a bug.
4. Host a first WinUI control (see samples) to confirm Islands initialized.

## Common first-run issues

- **`PlatformNotSupportedException` at `Expand()`** — you're below Windows 10
  1809, or on a SKU without the required XAML runtime. Check `winui-expand doctor`.
- **Backdrop missing on Windows 11** — check that the window isn't already
  setting its own background brush/color over the backdrop, and that
  transparency effects are enabled in Windows Settings.
- **Island control renders blank** — usually a missing Windows App SDK / XAML
  runtime dependency or a threading issue: Islands must be created on the UI
  (STA) thread.
- **Theme doesn't follow the system** — you passed `ThemeMode.Light/Dark`
  explicitly, or the host window overrides brushes after `Expand()`.

## Next steps

- [API reference](api-reference.md) — every method, option, and event.
- [Migration guide](migration-guide.md) — staged WinForms/WPF/Win32 paths.
- [FAQ](wiki/FAQ.md) — honest limits and frequently asked questions.
- Samples under `samples/` in the repository.
