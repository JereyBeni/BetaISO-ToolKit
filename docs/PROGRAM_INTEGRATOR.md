# Program Integrator

**Status: Planned. Not implemented.**

## Goal

Integrate user-supplied applications and installers into supported Windows installation media.

## Planned capabilities

- Import user-provided installer files.
- Record file name, version, architecture and SHA-256 hash.
- Configure supported setup stages and documented installer arguments.
- Preview integration actions and generate a manifest.
- Keep third-party files separate from BISO source code and licensing.

## Release requirements

Generation-specific setup adapters, command validation, hash/source tracking, safe argument handling and tests for success, failure and restart behavior are required.

BISO will not bundle third-party installers by default. Users are responsible for licensing and redistribution permissions.
