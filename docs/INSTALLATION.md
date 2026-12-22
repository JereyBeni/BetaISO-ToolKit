# Installation

## Requirements

BISO currently targets Windows and .NET 10 WPF. Install the .NET 10 SDK, 7-Zip command-line tools, wimlib-imagex, and optionally hivexregedit for offline registry evidence. These external tools are installed separately.

## Tool paths

The executables must be available on PATH or configured with environment variables:

| Variable | Executable |
|---|---|
| BISO_7Z_PATH | 7z.exe |
| BISO_WIMLIB_PATH | wimlib-imagex |
| BISO_HIVEXREGEDIT_PATH | hivexregedit |

Restart BISO after changing environment variables.

## Build

Run from the repository root in PowerShell:

    dotnet restore BetaISO.sln
    dotnet build BetaISO.sln --configuration Release
    dotnet run --project src/BetaISO.App/BetaISO.App.csproj

## Scan media

1. Start BISO.
2. Select an ISO or extracted setup folder.
3. Wait for structure and image metadata inspection.
4. Review image records, evidence, eligibility and warnings.

The scanner currently focuses on modern WIM-based Windows setup media. See COMPATIBILITY.md.

## Troubleshooting

- 7-Zip not found: install it or set BISO_7Z_PATH.
- wimlib-imagex not found: install a compatible build or set BISO_WIMLIB_PATH.
- Registry inspection unavailable: configure hivexregedit; this check is optional.
- Build remains Unverified: no unique verified database rule matches the detected product and build.
- Split-WIM inspection fails: confirm every part is present and belongs to the same set.

BISO treats source media as read-only input. Temporary working files are used for inspection. Only inspect or modify media you have permission to use.
