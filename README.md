# BetaISO Toolkit (BISO)

Windows desktop toolkit for inspecting, classifying, and eventually modifying Windows beta installation media.

**Creator:** Jeremiah  
**License:** MIT  
**Status:** Scanner development; no stable release yet.

The current implementation inspects installation media and reports build evidence. The Program Integrator has an early extracted-media preview for EXE/MSI installers on Windows Vista and newer setup trees. Lite Builder, Big Builder and output ISO reconstruction are not implemented.

## Scanner capabilities

- Lists ISO contents with 7-Zip or scans an extracted setup directory.
- Detects WIM, ESD and split-WIM installation images.
- Joins split install*.swm sets temporarily before inspection.
- Reads metadata for image indexes in WIM/ESD containers.
- Uses boot.wim as a metadata fallback when no install image exists.
- Optionally inspects each image's offline SOFTWARE hive for additional evidence.
- Classifies builds only when an exact build number and product-family rule exists in the evidence-backed database.
- Keeps unknown, duplicate or conflicting build records Unverified.
- Program Integrator preview: copies extracted Vista-or-newer setup media and adds user-selected EXE/MSI installers through the Windows Setup $OEM$ / SetupComplete mechanism. See [Program Integrator](docs/PROGRAM_INTEGRATOR.md) for limitations.

## Requirements

- Windows 10 or Windows 11
- .NET 10 SDK
- 7-Zip command-line executable (7z.exe)
- wimlib-imagex
- hivexregedit (optional, for offline registry evidence)

The tools must be available on PATH or configured with BISO_7Z_PATH, BISO_WIMLIB_PATH and BISO_HIVEXREGEDIT_PATH.

## Build and run

```powershell
dotnet restore BetaISO.sln
dotnet build BetaISO.sln --configuration Release
dotnet run --project src/BetaISO.App/BetaISO.App.csproj
```

### Publish a Windows executable

The app assembly is named `BISO.exe`. To create a self-contained Windows x64 publish folder locally:

```powershell
dotnet publish src/BetaISO.App/BetaISO.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

This command builds the executable; it does not mean a release binary is already available in the repository. The [BISO Windows executable workflow](.github/workflows/release.yml) builds a ZIP package and SHA-256 checksum on manual workflow runs or version tags (`v*`). External scanner tools such as 7-Zip and wimlib remain separate prerequisites.

See [Installation](docs/INSTALLATION.md) for setup details.

## Documentation

- [Roadmap and v1.0.0 scope](ROADMAP.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Installation](docs/INSTALLATION.md)
- [Scanner](docs/SCANNER.md)
- [Build database and evidence rules](docs/BUILD_DATABASE.md)
- [Compatibility matrix](docs/COMPATIBILITY.md)
- [Lite Builder](docs/LITE_BUILDER.md)
- [Big Builder](docs/BIG_BUILDER.md)
- [Program Integrator](docs/PROGRAM_INTEGRATOR.md)
- [FAQ](docs/FAQ.md)
- [Contributing](CONTRIBUTING.md)
- [Security policy](SECURITY.md)
- [Changelog](CHANGELOG.md)

## Build database

The database at database/builds.json is intentionally empty until exact build numbers, product families, classifications and evidence sources are independently verified. Do not add guessed historical build records.

## Compatibility and safety

Windows generations use different setup and servicing technologies. BISO will need generation-specific adapters; DISM is not universal.

Original media is read-only input. Scanner temporary files are created under the system temporary directory and cleaned up after inspection. Unknown or conflicting build metadata is never accepted as beta. Filenames and volume labels are not proof of build identity.

Only use software and media you have permission to inspect or modify. BISO does not grant rights to Windows files, Microsoft trademarks or third-party packages.

## Versioning

BISO follows Semantic Versioning. The first stable milestone is **v1.0.0**, scoped to a reliable and tested Scanner. The Lite Builder, Big Builder, Program Integrator, legacy adapters and ISO reconstruction are post-v1.0.0 milestones unless the roadmap is explicitly revised.

See [ROADMAP.md](ROADMAP.md) for release gates.
