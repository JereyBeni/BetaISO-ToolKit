# Lite Builder

**Status: Planned. Not implemented.**

## Goal

Create a smaller Windows beta installation image by removing explicitly selected optional components and optimizing media layout.

## Planned capabilities

- Component and dependency inventory for supported generations.
- Explain dependencies and warn about setup, servicing, driver or application impact.
- Conservative presets and reviewable change list.
- Work on a copy of the source image, never the original.
- Build manifest listing removed components and tool versions.
- Validate output structure and report anything not verified.

## Release requirements

A generation-specific servicing adapter, tested dependency rules, dry-run preview, explicit confirmation and end-to-end installation tests are required. Never label a component safe to remove without evidence for the target generation and build.
