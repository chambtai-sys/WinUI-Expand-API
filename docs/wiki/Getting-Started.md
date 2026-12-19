# Getting Started

Bring WinUI to the app you already have — Win32, WPF, or WinForms — in one
fluent chain.

## Prerequisites

- **Windows 10 version 1809+** (XAML Islands floor); **Windows 11** for Mica
  and full WinUI 3 fidelity.
- ** .NET 8** recommended for WPF/WinForms adapters.
- **Source access** to your app: you reference the library, rebuild, and
  redistribute. Closed/third-party apps cannot be converted.
- Optional: run `winui-expand doctor` (from `tools/`) to verify your machine
  and project against these floors.

## Install

> Alpha: until NuGet publishing, reference the projects from `src/` or a local
> feed. Intended package IDs:

```powershell
dotnet add package WinUIExpand
dotnet add package WinUIExpand
```

## First expansion

### WPF

```csharp
// App.xaml.cs — OnStartup, before showing the main window
WinUIExpand.For(this)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
```

### WinForms

```csharp
// Program.cs — before Application.Run
var mainForm = new MainForm();
WinUIExpand.For(mainForm)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
Application.Run(mainForm);
```

### Win32

```csharp
WinUIExpand.ForWindow(hwnd)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
```

## Check it worked

- On Windows 11: Mica backdrop + system light/dark following.
- On Windows 10 1809+: theming and Islands work; Mica degrades to a solid
  Fluent surface (expected, not a bug).
- Host a first WinUI control from the samples to confirm Islands initialized.

## Next

- [FAQ](FAQ.md)
- Repository docs: `docs/getting-started.md` (full version),
  `docs/api-reference.md`, `docs/migration-guide.md`.
