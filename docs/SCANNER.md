# BISO Scanner

## Purpose

The Scanner inspects Windows installation media and gathers evidence about its structure and Windows image metadata. It does not modify source media.

## Current pipeline

1. Accept an ISO file or extracted setup directory.
2. For an ISO, list archive entries using 7-Zip.
3. Identify known setup files and image containers.
4. Prefer install.wim, then install.esd, then a split install*.swm set. A boot image can be a fallback when no install image exists.
5. Read image metadata and enumerate image indexes.
6. When compatible tools are available, attempt offline SOFTWARE-hive inspection.
7. Compare product family and build number with exact database rules.
8. Report eligibility, evidence and warnings.

## Classification

- Eligible: one matching rule explicitly identifies the image as Beta and allows it.
- Rejected: a matching rule denies it or classifies it as a non-beta release.
- Unverified: no unique verified rule exists, or evidence is insufficient or conflicting.
- Unsupported: reserved for formats the scanner cannot inspect.

The current build database is intentionally empty. Scans therefore remain Unverified until evidence-backed rules are added.

## Current limitations

- The modern WIM/ESD pipeline is not a universal Windows installer parser.
- Registry inspection is optional and depends on external tools.
- Split-WIM inspection requires a complete, correctly named set.
- Build number alone does not prove beta identity.
- DOS, Windows 1.x–9x and text-mode NT setup formats need dedicated adapters.
- A successful scan does not guarantee that media is bootable or safe to service.

## Bug reports

Include the BISO version or commit, host Windows version, media generation, input type, warnings and a sanitized report. Do not upload copyrighted or private installation media.
