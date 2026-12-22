# Big Builder

**Status: Planned. Not implemented.**

## Goal

Add optional Windows components, features and packages to supported beta installation images.

## Planned capabilities

- Import supported packages and component payloads.
- Check architecture, build, language and dependency compatibility.
- Detect conflicts and duplicates before servicing.
- Preview planned changes.
- Record package identities, hashes and servicing operations in a manifest.
- Validate the resulting image and report unresolved dependencies.

## Release requirements

Generation-specific servicing adapters, package compatibility checks, reproducible operation logs, source/output integrity checks and tests using legally obtained sample packages are required.

Arbitrary packages must never be assumed compatible with every Windows build.
