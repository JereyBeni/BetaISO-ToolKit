# Architecture

## Design rules
1. Detection is evidence-based. Filenames and volume labels are hints, not proof.
2. Eligibility is deny-by-default. Unknown builds are unverified, never silently accepted.
3. Original media is immutable input.
4. Builders use generation-specific adapters and explicit capability checks.
5. Every build writes to a separate output and records a manifest.

## Layers
- App: WPF user interface.
- Core: domain models and contracts.
- Scanner: ISO and extracted-folder structure inspection, image metadata, offline registry inspection, and classification.
- Adapters: generation-specific readers and servicing implementations (future).
- Builders: Lite, Big, and Program Integrator (future).
- Exporter: boot structure preservation and output validation (future).

## Scanner pipeline
1. List the ISO with 7-Zip, or enumerate an extracted setup directory.
2. Prefer install.wim, then install.esd, then a split install*.swm set. Fall back to boot.wim only when no install image exists.
3. For split media, join the SWM parts into a temporary WIM using wimlib-imagex. Temporary files are deleted after inspection.
4. Read the WIM XML and enumerate every IMAGE record, not only the first index.
5. For each image index, attempt to extract Windows/System32/config/SOFTWARE with wimlib-imagex.
6. When hivexregedit is available, inspect the offline CurrentVersion registry key for ProductName, EditionID, CurrentVersion, CurrentBuildNumber/CurrentBuild, BuildLabEx, and InstallationType.
7. Match build number and product family against database/builds.json. A missing, duplicate, or conflicting rule remains Unverified.

## External tools
- 7-Zip: ISO directory listing and extraction.
- wimlib-imagex: WIM/ESD metadata, split-WIM joining, and image file extraction.
- hivexregedit: optional read-only inspection of an offline registry hive. BISO does not load the hive into the live Windows registry.

Tool paths can be overridden with BISO_7Z_PATH, BISO_WIMLIB_PATH, and BISO_HIVEXREGEDIT_PATH.

## Classification
A production rule must include product family, exact build number, release classification, allow/deny decision, and evidence source. Duplicate or conflicting rules are unverified. Only an explicitly classified Beta build is eligible. Alpha, Release Candidate, Insider/Development, RTM, Service Pack, and Final are rejected. Unknown remains Unverified. The checked-in database is empty by design: adding an unverified historical build would undermine the eligibility gate.

## Current limitations
- Registry inspection depends on compatible wimlib-imagex and hivexregedit builds and may not work with every legacy image.
- Multi-volume SWM joining depends on the SWM set being complete and correctly named.
- Build metadata can differ between WIM XML and the offline SOFTWARE hive; registry build values are preferred, and disagreements should be reviewed.
- Legacy DOS/Windows 1.x–9x and NT 5.x media do not use the modern WIM pipeline and need separate generation adapters.
- Lite, Big, Program Integrator, output ISO reconstruction, and boot validation remain future modules.

## Generation adapters
Legacy DOS/Windows 1.x–9x setup media, NT 5.x text-mode setup, Longhorn/Vista-era WIM images, and modern Windows servicing require separate implementations. DISM is not universal.
