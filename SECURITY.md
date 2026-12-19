# Security Policy

## Supported versions

WinUI Expand API is in alpha (0.x). Security fixes land on the latest release
only; older alpha builds are not patched — please upgrade before reporting
issues that may already be fixed.

| Version | Supported |
| --- | --- |
| 0.1.x (latest) | ✅ |
| < 0.1.0 | ❌ |

## Reporting a vulnerability

Please **do not** open a public issue for security vulnerabilities.

Instead, report privately to the maintainer, Perseu
([@chambtai-sys](https://github.com/chambtai-sys)), via GitHub's private
vulnerability reporting on this repository (Security tab → "Report a
vulnerability") once the repository is published. Include:

- A description of the issue and its impact
- Steps to reproduce (host framework, Windows build, packaging, fluent chain)
- Any proof-of-concept, kept minimal

You can expect an acknowledgment within a few days. Please allow reasonable
time for a fix before public disclosure; credit will be given in the changelog
unless you prefer to stay anonymous.

## Scope notes

- This library runs **in-process in an app you own and rebuild**. It does not
  patch, inject into, or modify other applications, and reports premised on
  converting closed/third-party binaries are out of scope.
- Vulnerabilities in Windows itself, XAML Islands, or the Windows App SDK
  should be reported to Microsoft; if this library's usage amplifies one, tell
  us too.
