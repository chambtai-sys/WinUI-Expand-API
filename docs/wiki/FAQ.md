# FAQ

## Can this convert any app to WinUI, even closed-source ones?

No — and neither can anything else. WinUI Expand API works by being referenced
from an app you own, then rebuilt and redistributed. Closed/third-party apps
cannot be force-converted or binary-patched; there is no injection or patching
surface in this library, by design. If you don't have the source, this tool
isn't for that app.

## Will my existing controls become WinUI controls automatically?

No. A WinForms `DataGridView` or a WPF `DataGrid` stays exactly what it is.
What changes first is the frame: Fluent theme, system backdrop, and the
ability to host real WinUI controls (via XAML Islands) alongside legacy ones.
You then migrate surface by surface, at your pace — staying hybrid forever is
a legitimate end state.

## Which Windows versions are supported?

- **Windows 10 version 1809+** — XAML Islands, Fluent theming, Acrylic.
- **Windows 11** — Mica backdrop and full WinUI 3 fidelity.
- **Below 1809** — unsupported; `Expand()` throws `PlatformNotSupportedException`
  with a clear message instead of failing mysteriously.

On Windows 10, a Mica request degrades gracefully to a solid Fluent surface.
Check `IWinUIExpansion.IsMicaActive` if your code needs to know what applied.

## Do I need MSIX packaging?

Not to start. Unpackaged apps support the core scenarios (theme, Islands,
backdrops). Some Windows App SDK features prefer or require a sparse package
or full MSIX; the migration guide's packaging table shows the trade-offs.
Start unpackaged and let feature needs drive packaging changes.

## WPF, WinForms, or Win32 — which path is best supported?

All three are first-class hosts: WPF and WinForms via adapters
(`WinUIExpand.For(app)`), Win32 via `WinUIExpand.ForWindow(hwnd)` from a
managed shim. The staged migration paths differ slightly per framework — see
`docs/migration-guide.md` in the repository.

## What are the known rough edges?

XAML Islands seams, mostly: focus traversal and Tab order across the island
boundary, airspace/z-order between HWND-based and XAML content, and occasional
IME/accessibility quirks. These follow Microsoft's Islands rules; the
migration guide calls out where to test (DPI scaling, keyboard flow, UI
Automation).

## How does this relate to WinUI Expand?

[WinUI Expand](https://github.com/chambtai-sys/WinUI-Expand) is the sibling
project spreading WinUI into apps from the app side. WinUI Expand API is the
developer-facing library you reference from your own codebase. Same author
(Perseu, [@chambtai-sys](https://github.com/chambtai-sys)), same honest-limits
philosophy, MIT licensed.

## Is it production-ready?

It's **0.1.0 alpha**: the core chain (theme, Islands, Mica/Acrylic, WPF +
WinForms adapters) is the focus, and APIs may change before 1.0. Pin versions,
read the changelog on upgrade, and file issues with your Windows build number —
backdrop/Islands behavior is build-specific.

## Can I use it commercially?

Yes — MIT license. Attribution appreciated, not required beyond the license
notice.
