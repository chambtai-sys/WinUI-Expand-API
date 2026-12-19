# AGENTS.md — House Rules for WinUI Expand API

Instructions for AI agents (and humans) working in this repository.

## Project identity

- **WinUI Expand API**: a fluent API/library to expand WinUI onto existing
  Win32/WPF/WinForms apps the developer owns.
- Author: Perseu (GitHub: `chambtai-sys`). License: MIT.
- Sibling project: WinUI Expand — https://github.com/chambtai-sys/WinUI-Expand
- Canonical fluent chain (keep docs/examples consistent with this shape):

  ```csharp
  WinUIExpand.For(app)
      .UseFluentTheme(ThemeMode.System)
      .AddXamlIslands()
      .WithMicaBackdrop()
      .Expand();
  ```

## Hard rules

1. **No Copilot.** Do not use Copilot chat/completions/edits for this project.
   The assigned agent does the work.
2. **No publishing without explicit approval.** Do not push to GitHub, publish
   NuGet packages, or create releases unless Perseu explicitly asks in that
   task. Local commits only when asked.
3. **Honest limits, always.** Every user-facing doc/feature must stay truthful:
   - Closed/third-party apps cannot be force-converted or binary-patched;
     source access + rebuild are required. Never imply otherwise.
   - Existing legacy controls are not auto-converted.
   - Windows 10 1809+ floor for XAML Islands; Windows 11 for Mica/full WinUI 3.
   - Graceful degradation must be reported, not hidden (e.g. `IsMicaActive`).
4. **Stay in scope.** A docs task touches docs only; a code task touches code
   only — unless the task explicitly spans both. In particular, docs work must
   not modify `src/`, `samples/`, or `tools/` code.
5. **Real over rendered.** Screenshots must be real captures of the running
   software. Concept images only when explicitly requested, and labeled.

## Conventions

- Docs live in `README.md`, `docs/` (getting-started, api-reference,
  migration-guide), and `docs/wiki/` (Home, Getting-Started, FAQ — mirrors of
  the GitHub wiki, kept in-repo so they version with the code).
- Keep README, wiki, and `docs/` consistent: API names, Windows floors, and
  the fluent chain must match everywhere. When the API changes, update
  `docs/api-reference.md` first, then README/wiki.
- `CHANGELOG.md` follows Keep a Changelog + SemVer; add entries under
  **Unreleased** as part of any user-visible change.
- CI is `.github/workflows/ci.yml`: `windows-latest`, `dotnet build` +
  `dotnet test`. Keep it green; don't weaken it to pass.
- Badge URLs in the README are placeholders until the repo/NuGet package are
  published — replace them only with real, verified URLs.

## Verification

- Report what was actually verified (build/test output, file list), not
  intentions. If something couldn't be checked (e.g. no Windows machine for
  Mica), say so plainly.
