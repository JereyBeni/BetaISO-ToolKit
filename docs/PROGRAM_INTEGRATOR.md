# Program Integrator

**Status: Preview implementation. Testing and compatibility validation are still required.**

## Supported adapter

The first adapter targets extracted Windows Vista and newer setup trees that contain a root-level `setup.exe` and a `sources` directory. It uses the Windows Setup `$OEM$` folder layout and `SetupComplete.cmd`.

Legacy Windows XP/2000/NT, DOS and Windows 9x setup media are not supported by this adapter. ISO files must first be extracted; direct ISO modification and ISO reconstruction are not implemented.

## Current workflow

1. Select the root of an extracted Windows setup tree.
2. Select an existing parent directory and enter a new output folder name.
3. Add one or more EXE or MSI installers.
4. Optionally enter installer arguments for each item. BISO does not guess vendor-specific silent switches.
5. Confirm creation. BISO copies the complete setup tree to the new output directory and leaves the source untouched.

The generated copy contains:

- `sources/$OEM$/$1/BISO/Apps/`: copied installer files, mapped to `%SystemDrive%\BISO\Apps` during setup.
- `sources/$OEM$/$$/Setup/Scripts/SetupComplete.cmd`: Windows Setup entry point.
- `sources/$OEM$/$$/Setup/Scripts/BISO-InstallApps.ps1`: installer launch script.
- `sources/$OEM$/BISO-ProgramIntegrator.json`: integration manifest with installer arguments and SHA-256 hashes.

MSI packages are launched through Windows Installer (`msiexec /i`). EXE packages are launched directly. The script waits for each installer and records exit codes in `%WINDIR%\Setup\Scripts\BISO-InstallApps.log`.

## Safety and limitations

- The original setup folder is never edited.
- The output directory must not already exist. BISO will not overwrite it.
- Existing `SetupComplete.cmd` or `BISO-InstallApps.ps1` files cause the operation to stop. Existing setup scripts are not merged or replaced.
- Only EXE and MSI installers are currently accepted. MSIX, APPX, drivers, updates and reboot orchestration are not implemented.
- Installer arguments are supplied by the user and passed to the installer. BISO does not verify vendor-specific switches or installer trust.
- Installers run during SetupComplete with elevated SYSTEM privileges. Only integrate installers you trust and have permission to use.
- Test the resulting setup media in a virtual machine before installing on physical hardware.
- This preview copies extracted media only. It does not generate a bootable ISO.

## Release requirements

The preview needs automated tests, representative Windows Setup validation, robust handling of installer failures and restart-required exit codes, and compatibility testing before being considered stable.

BISO does not bundle third-party installers by default. Users are responsible for licensing and redistribution permissions.
