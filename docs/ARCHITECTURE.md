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
- Scanner: ISO and extracted-folder structure inspection.
- Adapters: generation-specific readers and servicing implementations (future).
- Builders: Lite, Big, and Program Integrator (future).
- Exporter: boot structure preservation and output validation (future).

## Current scanner
The initial scanner lists recognizable setup files from an ISO using 7-Zip, or checks an extracted directory directly. It does not yet read offline registry hives or WIM metadata. Eligibility therefore remains Unverified.

## Classification
A production rule must include product family, exact build number, release classification, allow/deny decision, and evidence source. Duplicate or conflicting rules are unverified. RTM, Service Pack, and final releases are rejected.

## Generation adapters
Legacy DOS/Windows 1.x–9x setup media, NT 5.x text-mode setup, Longhorn/Vista-era WIM images, and modern Windows servicing require separate implementations. DISM is not universal.
