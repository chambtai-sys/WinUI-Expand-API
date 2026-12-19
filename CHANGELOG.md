# Changelog

All notable changes to WinUI Expand API are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
During the 0.x alpha, minor versions may contain breaking API changes.

## [Unreleased]

### Planned
- Win32 adapter hardening and per-window expansion.
- Theme-change events and sparse-package guidance.

## [0.1.0] - 2026

Initial alpha release.

### Added
- Fluent entry point: `WinUIExpand.For(app)` / `WinUIExpand.ForWindow(hwnd)` with
  `UseFluentTheme(ThemeMode)`, `AddXamlIslands()`, `WithMicaBackdrop()`,
  `WithAcrylicBackdrop()`, and `Expand()` returning a disposable `IWinUIExpansion`.
- Fluent theming with `ThemeMode.System`, `ThemeMode.Light`, and `ThemeMode.Dark`.
- XAML Islands hosting for WinUI/UWP XAML controls inside existing windows
  (Windows 10 version 1809+).
- Mica backdrop on Windows 11 with graceful fallback to a solid Fluent surface;
  Acrylic backdrop on Windows 10 1809+.
- WPF and WinForms adapters; Win32 host via window handle.
- Capability detection at `Expand()` time with clear errors below the OS floor.
- Samples for WPF and WinForms, plus a `doctor`/`init` CLI under `tools/`.
- Documentation: README, getting started, API reference, migration guide
  (WinForms/WPF/Win32), and wiki pages (Home, Getting Started, FAQ).

### Known limitations
- Closed/third-party apps cannot be converted; source access and a rebuild are required.
- Existing legacy controls are not auto-converted; migration is surface by surface.
- Mica and full WinUI 3 fidelity require Windows 11.
