# WinUI Expand API — Wiki

Welcome! **WinUI Expand API** is a fluent API/library to expand WinUI onto
existing Win32, WPF, and WinForms applications — incrementally, without a
rewrite.

```csharp
WinUIExpand.For(app)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
```

## Start here

- [Getting Started](Getting-Started.md) — prerequisites, install, first run.
- [FAQ](FAQ.md) — honest limits, Windows version floors, packaging, and more.

## In the repository

- README — overview, quickstart (WPF + WinForms), capability matrix, roadmap.
- `docs/api-reference.md` — every method, option, and event.
- `docs/migration-guide.md` — staged WinForms, WPF, and Win32 migration paths.
- `samples/` — runnable starter apps; `tools/` — `doctor`/`init` CLI.

## The short version

- **You need source access.** Closed/third-party apps cannot be force-converted
  or binary-patched — by this library or any other.
- **Windows 10 1809+** for XAML Islands and Fluent theming; **Windows 11** for
  Mica and full WinUI 3 fidelity. Graceful fallback in between.
- **Incremental by design:** theme and backdrop first, then host real WinUI
  controls surface by surface. Existing controls are not auto-converted.

## About

Created by Perseu ([@chambtai-sys](https://github.com/chambtai-sys)), MIT
licensed. Sibling project: [WinUI Expand](https://github.com/chambtai-sys/WinUI-Expand).
