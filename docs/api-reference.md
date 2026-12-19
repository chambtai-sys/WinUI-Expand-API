# API Reference

Namespace: `WinUIExpand` (core), one package for all hosts,
`WinUIExpand`, and `WinUIExpand`.

> Alpha (0.1.0): signatures may change before 1.0. This page is the source of
> truth when samples lag behind.

## Entry points

### `WinUIExpand.For(object app)`

Starts an expansion builder for a supported host:

- WPF: `System.Windows.Application`
- WinForms: `System.Windows.Forms.Form` (the main form)

Returns `IWinUIExpansionBuilder`. Throws `ArgumentNullException` for `null`
and `ArgumentException` for an unsupported host type.

### `WinUIExpand.ForWindow(IntPtr hwnd)`

Starts an expansion builder for a Win32 window handle. The window must belong
to the calling process and be created on the calling (UI) thread. Throws
`ArgumentException` for `IntPtr.Zero` or a handle from another process.

## Builder methods

All builder methods return the builder for chaining. Order matters only in that
`Expand()` must be last; theme/islands/backdrop calls may be chained in any
order, and repeating a call replaces the previous setting.

### `.UseFluentTheme(ThemeMode mode)`

Applies Fluent theming to hosted XAML content and, where the host supports it,
window chrome.

```csharp
public enum ThemeMode
{
    System, // follow Windows light/dark, live
    Light,
    Dark
}
```

- Minimum Windows: 10 1809+.
- `ThemeMode.System` subscribes to system theme changes for the expansion's
  lifetime; no restart needed when the user toggles dark mode.

### `.AddXamlIslands()`

Initializes the XAML Islands host so WinUI/UWP XAML controls can be hosted
inside existing windows (e.g. via the adapter host controls such as
`XamlIslandHost`).

- Minimum Windows: 10 1809+ (the Islands floor).
- Must run on the UI (STA) thread.
- Airspace note: island content is HWND-backed; z-order against other
  HWND-based content follows standard Islands rules.

### `.WithMicaBackdrop()`

Requests the Mica system backdrop for the main window.

- Minimum Windows: **11** (22H2+ recommended).
- On Windows 10 or when transparency effects are disabled, degrades gracefully
  to a solid Fluent surface — no exception.
- The host window must not paint an opaque background over the backdrop.

### `.WithAcrylicBackdrop()`

Requests the Acrylic system backdrop. Available on Windows 10 1809+; useful as
a deliberate choice or as the Windows 10 fallback aesthetic.

### `.Expand()`

Commits the configuration:

1. Runs capability detection (OS build, runtime presence, packaging).
2. Applies theme, initializes Islands, and attaches the backdrop, degrading or
   failing per feature as documented above.
3. Hooks lifetime to the host window and returns an `IWinUIExpansion`.

```csharp
IWinUIExpansion expansion = WinUIExpand.For(app)
    .UseFluentTheme(ThemeMode.System)
    .AddXamlIslands()
    .WithMicaBackdrop()
    .Expand();
```

- Call once per app/main window, early, on the UI thread, before showing the
  main window where possible.
- Throws `PlatformNotSupportedException` below Windows 10 1809.
- Throws `InvalidOperationException` if called twice for the same host without
  disposing the first expansion.

## `IWinUIExpansion`

The handle returned by `Expand()`. Implements `IDisposable`.

| Member | Description |
| --- | --- |
| `ThemeMode CurrentTheme { get; }` | The effective theme (`Light`/`Dark` resolved from `System`). |
| `bool IsMicaActive { get; }` | Whether Mica actually applied (vs. degraded fallback). |
| `bool AreIslandsAvailable { get; }` | Whether the XAML Islands host initialized. |
| `event EventHandler<ThemeChangedEventArgs> ThemeChanged` | Raised when the effective theme changes (including system toggles under `ThemeMode.System`). |
| `void Dispose()` | Unhooks theme/backdrop lifetime and releases the Islands host. Safe to call more than once. |

Keep the handle for the app's lifetime; disposing early removes theming and
backdrop hooks. Process exit without disposal is fine.

## Errors at a glance

| Exception | When |
| --- | --- |
| `ArgumentNullException` | `For(null)` |
| `ArgumentException` | Unsupported host type; invalid/cross-process `HWND` |
| `PlatformNotSupportedException` | Windows below 10 1809 |
| `InvalidOperationException` | Double `Expand()` on the same host; called off the UI thread |

## Honest limits (API-level)

- No API converts existing legacy controls automatically, and none operates on
  apps you don't own: there is deliberately no attach-to-process, injection, or
  binary-patching surface.
- Backdrop and theme APIs report what actually applied (`IsMicaActive`,
  `CurrentTheme`) rather than pretending unsupported features worked.
