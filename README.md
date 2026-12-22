# BetaISO Toolkit (BISO)

Windows desktop toolkit for inspecting, classifying, and eventually modifying Windows beta installation media.

**Status:** scanner development. The current implementation inspects installation media and reports build evidence. Lite/Big media builders and program integration are not implemented yet.

## Scanner capabilities
- Lists ISO contents with 7-Zip or scans an extracted setup directory.
- Detects WIM, ESD, and split-WIM installation images.
- Joins split install*.swm sets temporarily before inspection.
- Reads metadata for every image index in WIM/ESD containers.
- Uses boot.wim as a fallback when no install image exists.
- Optionally extracts each image's offline SOFTWARE hive and reads Windows CurrentVersion values using hivexregedit.
- Classifies builds only when an exact build number and product-family rule exists in the evidence-backed database.
- Keeps unknown, duplicate, or conflicting build records Unverified.

## Requirements
- Windows 10 or Windows 11
- .NET 10 SDK
- 7-Zip command-line executable (7z.exe)
- wimlib-imagex
- hivexregedit (optional, for offline registry evidence)

The tools must be available on PATH or configured with:
- BISO_7Z_PATH
- BISO_WIMLIB_PATH
- BISO_HIVEXREGEDIT_PATH

## Build and run
```powershell
dotnet build BetaISO.sln --configuration Release
dotnet run --project src/BetaISO.App/BetaISO.App.csproj
```

## Build database
Edit database/builds.json to add a rule only after independently verifying the exact build number, product family, release classification, and source evidence. The checked-in database is empty intentionally. Do not add guessed build numbers.

## Compatibility and safety
Windows 1.x through Windows 11 use different setup and servicing technologies. BISO will need generation-specific adapters; DISM is not universal.

Original media is read-only input. Scanner temporary files are created under the system temporary directory and cleaned up after inspection. Unknown or conflicting build metadata is never accepted as beta. Filenames and volume labels are not proof of build identity. Only use software and media you have permission to modify and redistribute.

## Roadmap
- [x] ISO and extracted-folder structure inspection
- [x] WIM/ESD image-index metadata inspection
- [x] Split-WIM joining for scan
- [x] Optional offline SOFTWARE registry inspection
- [x] Evidence-backed eligibility engine integration
- [ ] Verified historical beta build database
- [ ] Legacy setup adapters (DOS, Windows 1.x–9x, NT 5.x)
- [ ] Lite Builder
- [ ] Big Builder
- [ ] Program Integrator
- [ ] Output ISO reconstruction and boot validation

See docs/ARCHITECTURE.md for implementation notes. Licensed under MIT; see LICENSE.
