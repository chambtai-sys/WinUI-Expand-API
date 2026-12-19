# Migration Guide

WinUI Expand API is an **incremental** migration tool: modernize the frame
first, then migrate surfaces one at a time. This guide gives a staged path for
each host framework. All paths assume you own the app's source and can rebuild
and redistribute it — closed/third-party apps cannot be converted, and existing
legacy controls are never auto-converted.

Shared floors: **Windows 10 1809+** for XAML Islands and theming;
**Windows 11** for Mica and full WinUI 3 fidelity. Below 1809, `Expand()`
throws `PlatformNotSupportedException` — decide your support floor before you
start, and consider gating the expansion behind an OS check if you still ship
to older Windows.

---

## WinForms path

**Stage 0 — Baseline.** Confirm the app runs on  .NET 8 (or plan that move
first; it pays for itself). Note your main form and startup path.

**Stage 1 — Frame.** Add the fluent bootstrap in `Program.cs` before
`Application.Run`:

```csharp
var mainForm = new MainForm();
WinUIExpand.For(mainForm)
    .UseFluentTheme(ThemeMode.System)
    .WithMicaBackdrop()
    .Expand();
Application.Run(mainForm);
```

Ship that. Users get Fluent theming and (on Windows 11) Mica with zero control
changes. Watch for forms that hard-code `BackColor` — they'll paint over the
backdrop; clear or theme those colors.

**Stage 2 — First island.** Add `.AddXamlIslands()` and host one high-value
WinUI control (e.g. `NavigationView` for the shell, or a modern settings page)
via the WinForms island host control. Keep the rest of the form native.

**Stage 3 — Surface by surface.** Replace one form/panel at a time with hosted
WinUI content. Mind the seams: Tab order across the island boundary, airspace
(island content vs. overlapping WinForms controls), and DPI scaling — test at
100%/150%/200%.

**Stage 4 — Decide the endgame.** Stay hybrid indefinitely (a legitimate end
state), or let the island share grow until a WinUI 3 shell with legacy islands
in reverse makes sense.

WinForms-specific notes:

- `ApplicationConfiguration.Initialize()` (or `EnableVisualStyles`) should run
  before `Expand()`.
- MDI parents and heavy owner-drawn controls are the usual friction points;
  migrate those windows last.
- High-DPI: prefer `PerMonitorV2` in your app manifest.

## WPF path

**Stage 0 — Baseline.**  .NET 8 WPF, note your `App.xaml` startup and any
third-party theme libraries (they may fight Fluent brushes — plan to retire or
scope them).

**Stage 1 — Frame.** Bootstrap in `OnStartup` before showing the main window:

```csharp
WinUIExpand.For(this)
    .UseFluentTheme(ThemeMode.System)
    .WithMicaBackdrop()
    .Expand();
```

Remove opaque `Background` brushes on the main window so Mica can show through;
let hosted content use Fluent theme resources instead of hard-coded colors.

**Stage 2 — First island.** Add `.AddXamlIslands()` and host a WinUI control
with the WPF `XamlIslandHost`. Good first candidates: navigation, settings,
media, or any control WPF lacks a modern equivalent for.

**Stage 3 — Surface by surface.** Migrate views to hosted WinUI where it earns
its keep; keep complex WPF data templates/grids until a WinUI equivalent is
clearly better. Watch focus traversal and keyboard shortcuts across the island
boundary, and `HwndHost` airspace interactions.

**Stage 4 — Decide the endgame.** Hybrid forever, or gradual inversion to a
WinUI 3 shell. WPF's XAML skills transfer well; the main cost is control-by-
control parity checks.

WPF-specific notes:

- Existing `ResourceDictionary` themes: layer Fluent resources last so they win,
  or scope legacy dictionaries to unmigrated windows.
- `AllowsTransparency` windows and custom chrome interact with backdrops —
  test your title-bar drag/resize behavior after Stage 1.

## Win32 path

**Stage 0 — Baseline.** Identify your main window procedure and message loop,
and where a managed host/shim can live (C++/CLI, a .NET host process, or
hosting the CLR). Pure native apps need that managed foothold — the library is
a .NET API and does not patch binaries.

**Stage 1 — Frame.** From the managed shim, after creating the main window:

```csharp
WinUIExpand.ForWindow(hwnd)
    .UseFluentTheme(ThemeMode.System)
    .WithMicaBackdrop()
    .Expand();
```

Ensure your `WM_ERASEBKGND`/paint handling doesn't fill an opaque background
over the backdrop.

**Stage 2 — First island.** Add `.AddXamlIslands()` and host WinUI content in a
child region of the main window. Route focus and keyboard input deliberately —
the island is an HWND subtree with its own focus semantics.

**Stage 3 — Surface by surface.** Grow hosted regions; keep performance-
critical native rendering (custom GDI/Direct2D surfaces) native as long as it
serves you. Watch DPI (`WM_DPICHANGED`), theme-change messages, and
accessibility (UI Automation across the boundary).

**Stage 4 — Decide the endgame.** Long-lived hybrid is common for Win32
codebases and fully supported by this approach.

Win32-specific notes:

- The `HWND` must belong to your process and UI thread; cross-process handles
  are rejected by design.
- Packaging: sparse packages unlock more Windows App SDK surface for Win32
  apps without full MSIX conversion — evaluate at Stage 2.

---

## Packaging guidance (all hosts)

| Packaging | Core theme/islands/backdrop | Notes |
| --- | --- | --- |
| Unpackaged | ✅ | Simplest start; some Windows App SDK features limited. |
| Sparse package | ✅ + more SDK surface | Good middle ground for Win32/legacy installers. |
| MSIX | ✅ full | Best Windows 11/WinUI 3 fidelity; biggest distribution change. |

Start unpackaged, prove value at Stage 1–2, then let feature needs — not
fashion — drive packaging changes.

## What migration will not do

- Convert a closed/third-party app (no source, no conversion — ever).
- Auto-convert existing controls; each surface migrates deliberately.
- Run below Windows 10 1809, or conjure Mica/full WinUI 3 on Windows 10.
- Hide Islands seams (focus, airspace, IME) — it surfaces them honestly so you
  can design around them.
