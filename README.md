# BetaISO Toolkit (BISO)

Windows desktop toolkit for inspecting, classifying, and eventually modifying Windows beta installation media.

**Status:** early foundation. The current implementation is a WPF shell and ISO structure inspector, not a finished ISO modifier.

## Modules planned
- Scanner: inspect ISO files and extracted setup folders.
- Eligibility engine: classify builds using a verified, evidence-backed database.
- Lite Builder: remove supported components and optimize media.
- Big Builder: add compatible Windows components and packages.
- Program Integrator: stage compatible application installers.
- Reports: record source hashes, operations, warnings, and output checks.

## Compatibility and safety
Windows 1.x through Windows 11 use different setup and servicing technologies. BISO will use generation-specific adapters. Unsupported operations must fail safely.

Original media is read-only input. Unknown or conflicting build metadata is never accepted as beta. Filenames are not proof of build identity. Only use software and media you have permission to modify and redistribute.

## Requirements
- Windows 10 or Windows 11
- .NET 10 SDK
- 7-Zip command-line executable (7z.exe) for ISO listing

Build and run:
- dotnet build BetaISO.sln
- dotnet run --project src/BetaISO.App/BetaISO.App.csproj

If 7-Zip is not on PATH, set BISO_7Z_PATH to the full path of 7z.exe.

See docs/ARCHITECTURE.md for implementation notes. No license has been selected yet.
