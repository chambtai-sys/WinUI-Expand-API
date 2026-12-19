# Contributing to WinUI Expand API

Thanks for helping expand WinUI onto the apps people already have. This project
is maintained by Perseu ([@chambtai-sys](https://github.com/chambtai-sys)) and
welcomes issues, repros, docs fixes, and pull requests.

## Ground rules (the honest-limits spirit)

- **Source-access only.** Features must work by referencing the library from an
  app you own and can rebuild. Binary patching, DLL injection, or converting
  closed/third-party apps are out of scope by design — PRs in that direction
  will be declined, however clever.
- **Graceful degradation.** Every feature checks the OS build (Windows 10 1809+
  for XAML Islands, Windows 11 for Mica/full WinUI 3) and either activates,
  degrades visibly, or fails with a clear error. No silent half-applied states.
- **No Copilot.** Contributions should be your own work; don't submit
  Copilot-generated code or text for this project.

## Getting set up

Prerequisites:

- Windows 10 version 1809+ (Windows 11 recommended to exercise Mica paths)
- .NET SDK 6 or later (see `global.json` if present)
- Visual Studio 2022+ or the `dotnet` CLI

```powershell
git clone <your-fork-url>
cd WinUI-Expand-API
dotnet build
dotnet test
```

CI runs the same build + test on `windows-latest`
(see [.github/workflows/ci.yml](.github/workflows/ci.yml)).

## Making changes

1. Open an issue first for anything larger than a small fix, so we can agree on
   scope and API shape before you invest in code.
2. Branch from `main`, keep the change focused, and match existing code style.
3. Add or update tests for behavior changes; update docs
   (`docs/api-reference.md`, migration guide, wiki) when the public API moves.
4. Add a `CHANGELOG.md` entry under **Unreleased**.
5. Make sure `dotnet build` and `dotnet test` pass locally on Windows.

## Reporting bugs

Include: Windows version/build, host framework (Win32/WPF/WinForms) and its
version, packaging (unpackaged/MSIX/sparse), the fluent chain you used, expected
vs. actual behavior, and a minimal repro if you can. Backdrop and Islands bugs
are notoriously build-specific — the OS build number matters.

## Security issues

Don't open public issues for vulnerabilities; follow [SECURITY.md](SECURITY.md).

## License

By contributing, you agree your contributions are licensed under the
[MIT License](LICENSE).
