# Roadmap

This roadmap separates the first usable preview from the first stable release. Dates are omitted until scope and testing are measurable.

## v0.1.0 — Scanner Preview

- [x] Initial WPF application and .NET solution structure.
- [x] ISO and extracted-folder structure inspection.
- [x] Initial WIM/ESD metadata reader path.
- [x] Initial conservative eligibility engine.
- [ ] Fix all known build failures.
- [ ] Add automated scanner and validator tests.
- [ ] Document external tool setup and current limitations.
- [ ] Produce the first Windows x64 self-contained `BISO.exe` publish build.
- [ ] Package the publish output as a ZIP and verify it on a clean Windows 10/11 machine.
- [ ] Add SHA-256 checksums and publish preview artifacts through GitHub Actions.

## v0.5.0 — Feature-complete Scanner Alpha

- [ ] Validate WIM, ESD and complete SWM sets against representative test media.
- [ ] Improve malformed-image handling, cancellation and cleanup.
- [ ] Add reliable architecture, edition and version extraction.
- [ ] Add reviewed, evidence-backed historical build records.
- [ ] Add scan report export (JSON and text).
- [ ] Add test fixtures that do not redistribute copyrighted Windows media.

## v0.9.0 — Release Candidate

- [ ] Freeze the first-release feature set.
- [ ] Complete supported-generation compatibility tests.
- [ ] Review external process invocation and temporary-file handling.
- [ ] Verify clean installation on supported Windows hosts.
- [ ] Publish known limitations and migration notes.
- [ ] Resolve all release-blocking bugs.

## v1.0.0 — Stable Scanner Release

The first stable release should be a dependable scanner, not a claim that every planned media-modification feature is finished.

- [ ] Release-quality WPF interface and clear scan states.
- [ ] Stable ISO and extracted-folder scanning for explicitly listed formats.
- [ ] Tested WIM/ESD/SWM handling for the supported matrix.
- [ ] Verified metadata extraction and evidence reporting.
- [ ] Evidence-backed beta classification database with documented provenance; unknown builds remain Unverified.
- [ ] Automated tests for classification, malformed media, missing tools and conflicting metadata.
- [ ] Scan report export and reproducible diagnostic logs.
- [ ] Clear compatibility matrix and installation documentation.
- [ ] CI build and tests pass on a clean runner.
- [ ] Publish a tested Windows x64 self-contained executable and ZIP release package.
- [ ] Verify required external tools are documented and are not incorrectly advertised as bundled.
- [ ] Versioned release notes and checksummed release artifacts.

## Post-v1.0.0

- [ ] Lite Builder with dependency-aware component removal and validation.
- [ ] Big Builder with package compatibility checks and servicing adapters.
- [x] Initial Program Integrator preview for extracted Windows Vista+ setup media, EXE/MSI installers and generated SetupComplete scripts.
- [ ] Program Integrator validation, automated tests, restart handling and additional generation-specific adapters.
- [ ] Output ISO reconstruction and boot validation.
- [ ] Legacy DOS, Windows 1.x–9x and older NT generation adapters.
- [ ] Expand historical build database as evidence is verified.

## Definition of done

A roadmap item is complete only when its code exists, automated tests cover critical behavior, documentation describes real limitations, and CI passes. A UI placeholder or design document alone does not count as implemented.
