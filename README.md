# WinUI Expand API

<p align="center">
  <strong>Bring WinUI to the app you already have.</strong><br/>
  A fluent API/library to expand WinUI onto existing Win32, WPF, and WinForms applications — incrementally, honestly, and without a rewrite.
</p>

<p align="center">
  <!-- TODO: replace placeholders once the repository and NuGet package are published -->
  <a href="#"><img alt="CI" src="https://img.shields.io/badge/CI-pending-lightgrey?style=flat-square" /></a>
  <a href="#"><img alt="NuGet" src="https://img.shields.io/badge/NuGet-0.1.0--alpha-blue?style=flat-square" /></a>
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/License-MIT-yellow.svg?style=flat-square" /></a>
  <img alt="Windows 10 1809+" src="https://img.shields.io/badge/Windows-10%201809%2B%20%7C%2011-0078D4?style=flat-square&logo=windows" />
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8-512BD4?style=flat-square&logo=dotnet" />
</p>

## 🎬 Trailer

[![Watch the trailer](docs/trailer-poster.jpg)](docs/trailer.mp4)


> **Status: 0.1.0 (alpha).** APIs may change before 1.0. Sibling project: [WinUI Expand](https://github.com/chambtai-sys/WinUI-Expand) — the app-facing side of spreading WinUI; this repo is the developer-facing library you reference from your own codebase.

---

## Why?

Millions of lines of production code live in WPF, WinForms, and Win32 apps that work perfectly well — they just look and feel like another era. A full rewrite to WinUI 3 / Windows App SDK is rarely realistic. WinUI Expand API takes the incremental path Microsoft itself designed for this: **XAML Islands**, **Fluent theming**, and **system backdrops (Mica/Acrylic)**, wrapped in one fluent call chain so you can modernize screen by screen instead of all at once.

```csharp
WinUIExpand.For(app)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
```

One chain. Your existing windows, your existing logic — with Fluent surfaces, modern controls hosted where you choose, and a backdrop that matches Windows 11.

## Quickstart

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
            .UseFluentTheme(ThemeMode.System)   // follow Windows light/dark
            .AddXamlIslands()                    // host WinUI controls in WPF windows
            .WithMicaBackdrop()                  // Windows 11; graceful fallback below
            .Expand();

        new MainWindow().Show();
    }
}
```

Then drop a WinUI control into any WPF window:

```xml
<!-- MainWindow.xaml -->
<Window xmlns:expand="clr-namespace:WinUIExpand;assembly=WinUIExpand" ...>
    <Grid>
        <expand:XamlIslandHost ControlType="Microsoft.UI.Xaml.Controls.NavigationView" />
    </Grid>
</Window>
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

### Win32 (native, via interop host)

```csharp
// From a C# host process or a managed shim loaded by your Win32 app:
WinUIExpand.ForWindow(hwnd)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
```

See [docs/getting-started.md](docs/getting-started.md) for installation, prerequisites, and a step-by-step first run, and [docs/migration-guide.md](docs/migration-guide.md) for per-framework migration paths.

## API at a glance

| Method | What it does | Minimum Windows |
| --- | --- | --- |
| `WinUIExpand.For(app)` | Entry point. Accepts a WPF `Application`, WinForms `Form`, or (via `ForWindow`) a Win32 `HWND`. | 10 1809+ |
| `.UseFluentTheme(ThemeMode)` | Applies Fluent light/dark/system theming to hosted content and, where supported, the host chrome. `ThemeMode`: `System`, `Light`, `Dark`. | 10 1809+ |
| `.AddXamlIslands()` | Initializes the XAML Islands host so WinUI/UWP XAML controls can live inside existing windows. | 10 1809+ |
| `.WithMicaBackdrop()` | Applies the Mica system backdrop to the main window. No-ops gracefully (solid Fluent surface) where unsupported. | 11 (22H2+ recommended) |
| `.WithAcrylicBackdrop()` | Applies Acrylic system backdrop (Windows 11+; degrades with a reported message below). | 11 (22000+) |
| `.Expand()` | Commits the configuration, hooks theme/backdrop lifetime to the host window, and returns an `IWinUIExpansion` handle (`IDisposable`). | 10 1809+ |

Full signatures, options, events, and disposal semantics: [docs/api-reference.md](docs/api-reference.md).

## Capability matrix

| Capability | Win32 | WPF | WinForms | Windows floor |
| --- | :---: | :---: | :---: | --- |
| Fluent theme (light/dark/system) | ✅ | ✅ | ✅ | 10 1809+ |
| XAML Islands (host WinUI controls) | ✅ | ✅ | ✅ | 10 1809+ |
| Acrylic backdrop | ⚠️ degrade | ✅ | ✅ | 11 (22000+) |
| Mica backdrop | ✅ | ✅ | ✅ | 11 |
| Full WinUI 3 / Windows App SDK controls | ⚠️ via Islands host | ⚠️ via Islands host | ⚠️ via Islands host | 11 for full fidelity |
| Automatic conversion of existing controls | ❌ | ❌ | ❌ | — (see honest limits) |

## Honest limits — read this first

WinUI Expand API is powerful within its lane. Outside that lane, no library can help, and we'd rather say so up front:

- **Closed / third-party apps cannot be force-converted.** If you don't have the source code, this library cannot turn someone else's compiled app into a WinUI app. There is no binary patching, no DLL injection, no magic. You need source access and the ability to rebuild and redistribute the app.
- **Your existing controls are not auto-converted.** A WinForms `DataGridView` stays a `DataGridView`. What changes is the frame around it: theme, backdrop, and the ability to host real WinUI controls alongside legacy ones, migrating surface by surface.
- **Windows version floors are real.** XAML Islands require **Windows 10 version 1809** or later. **Mica and full WinUI 3 fidelity require Windows 11.** On older systems the library degrades gracefully (solid Fluent surfaces, no backdrop) or, below 1809, refuses to initialize with a clear exception rather than failing mysteriously.
- **Islands have seams.** Focus traversal, airspace (z-order between HWND-based and XAML content), and IME/accessibility behavior across the island boundary follow Microsoft's XAML Islands rules — mostly good, occasionally quirky. The migration guide calls out the known rough edges.
- **Packaging matters.** Some Windows App SDK features prefer (or require) MSIX packaging or sparse packages. Unpackaged apps are supported for the core scenarios; the docs note where packaging changes what's possible.

If your app is yours, targets Windows 10 1809+, and you want a credible incremental path to Fluent/WinUI, this is built for you. If you were hoping to reskin arbitrary third-party binaries — that tool does not exist, and anyone selling it is overselling.

## Architecture

```
┌────────────────────────────────────────────────────────────────┐
│                        Your application                        │
│              Win32 HWND  ·  WPF Window  ·  WinForms Form       │
└───────────────────────────┬────────────────────────────────────┘
                            │  WinUIExpand.For(app)…Expand()
┌───────────────────────────▼────────────────────────────────────┐
│                      WinUI Expand API                          │
│  ┌──────────────┐  ┌───────────────┐  ┌─────────────────────┐  │
│  │ Fluent theme │  │ XAML Islands  │  │  System backdrops   │  │
│  │  engine      │  │     host      │  │   Mica / Acrylic    │  │
│  └──────┬───────┘  └──────┬────────┘  └──────────┬──────────┘  │
│         │     capability detection + graceful fallback         │
└─────────┼─────────────────┼──────────────────────┼─────────────┘
          │                 │                      │
┌─────────▼─────────────────▼──────────────────────▼─────────────┐
│   Windows platform:  XAML Islands · DWM backdrops · WinUI 3 /  │
│                      Windows App SDK · UWP XAML (1809+)        │
└────────────────────────────────────────────────────────────────┘
```

The core library is framework-agnostic; host detection (WPF / WinForms / Win32, via reflection, no compile-time host references) translates each host's window/lifetime model into the shared expansion pipeline. Capability detection runs once at `Expand()` time: every feature checks the OS build and either activates, degrades, or reports — never silently half-applies.

## Samples & CLI

- **Samples** (`samples/`): runnable WPF and WinForms starter apps showing theme switching, an Islands-hosted `NavigationView`, and Mica fallback behavior. Build and run instructions live in each sample's README.
- **CLI** (`tools/`): `winui-expand doctor` checks your machine/app for OS floor, packaging, and Islands prerequisites and prints a capability report; `winui-expand init` scaffolds the fluent bootstrap into an existing project. See `tools/README.md` (where present) for usage.

> Samples and tools evolve with the library; if a sample lags the API during alpha, the API reference is the source of truth.

## Roadmap

- **0.1.x (alpha)** — Fluent theme, XAML Islands host, Mica/Acrylic backdrops, WPF + WinForms adapters, doctor CLI.
- **0.2** — Win32 adapter hardening, per-window expansion, theme-change events, sparse-package guidance.
- **0.3** — Control migration helpers (common WinForms/WPF → WinUI control recipes), accessibility audit tooling.
- **1.0** — Stable API surface, NuGet release, full sample gallery, Windows App SDK latest alignment.

Roadmap items are intentions, not promises; issues and PRs that move them forward are very welcome.

## Documentation

- [Getting started](docs/getting-started.md)
- [API reference](docs/api-reference.md)
- [Migration guide](docs/migration-guide.md) — WinForms, WPF, and Win32 paths
- [Wiki](docs/wiki/Home.md) — Home, Getting Started, FAQ
- [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

## Contributing

Issues, repros, and PRs are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md). Please keep the honest-limits spirit: features that require binary patching or converting closed apps are out of scope by design.

## License

[MIT](LICENSE) © 2026 Perseu ([@chambtai-sys](https://github.com/chambtai-sys))

Sibling project: [WinUI Expand](https://github.com/chambtai-sys/WinUI-Expand).
