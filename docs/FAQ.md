# Frequently Asked Questions

## Does BISO currently modify Windows ISOs?

No. The current project is in scanner development. Lite Builder, Big Builder, Program Integrator and ISO reconstruction are planned.

## Why does my image show Unverified?

The build database is empty until exact build and product-family classifications have been verified. Unknown builds are not automatically treated as beta.

## Does BISO support every Windows generation?

Not yet. The current scanner focuses on modern WIM-based setup media. Older Windows releases need separate format-specific adapters. See COMPATIBILITY.md.

## Why are 7-Zip and wimlib required?

7-Zip lists and extracts ISO contents. wimlib-imagex reads WIM/ESD metadata and handles split-WIM operations. They are external dependencies.

## Is the source ISO modified?

No. Scanning uses the source as read-only input and temporary working files where needed.

## Can I redistribute a modified Windows ISO?

BISO does not grant rights to Windows files, Microsoft trademarks or third-party packages. You must have appropriate rights and follow applicable license terms.
