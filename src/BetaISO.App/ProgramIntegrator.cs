using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BetaISO.App;

public sealed class InstallerEntry
{
    public string SourcePath { get; init; } = "";
    public string FileName => Path.GetFileName(SourcePath);
    public string Arguments { get; set; } = "";
}

public sealed record IntegratedInstaller(string FileName, string Arguments, string Sha256);

public sealed record ProgramIntegrationManifest(
    string Product,
    string SetupAdapter,
    DateTimeOffset CreatedUtc,
    string SourceDirectoryName,
    IReadOnlyList<IntegratedInstaller> Installers);

public static class ProgramIntegrator
{
    public static Task<string> IntegrateAsync(
        string sourceDirectory,
        string outputDirectory,
        IReadOnlyCollection<InstallerEntry> installers,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Integrate(sourceDirectory, outputDirectory, installers, cancellationToken), cancellationToken);
    }

    private static string Integrate(
        string sourceDirectory,
        string outputDirectory,
        IReadOnlyCollection<InstallerEntry> installers,
        CancellationToken cancellationToken)
    {
        var source = Path.GetFullPath(sourceDirectory);
        var output = Path.GetFullPath(outputDirectory);

        if (!Directory.Exists(source))
            throw new DirectoryNotFoundException($"Source setup folder was not found: {source}");
        if (!File.Exists(Path.Combine(source, "setup.exe")) || !Directory.Exists(Path.Combine(source, "sources")))
            throw new InvalidOperationException("Select the root of an extracted Windows Vista-or-newer setup tree (setup.exe and sources\\ must exist).");
        if (installers.Count == 0)
            throw new InvalidOperationException("Add at least one installer file.");
        if (Directory.Exists(output) || File.Exists(output))
            throw new IOException("The output path already exists. Choose a new output folder; BISO will not overwrite it.");

        var sourcePrefix = source.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var outputPrefix = output.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (output.StartsWith(sourcePrefix, StringComparison.OrdinalIgnoreCase) ||
            source.StartsWith(outputPrefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The output folder must be outside the source setup folder.");

        var setupScripts = Path.Combine(source, "sources", "$OEM$", "$$", "Setup", "Scripts");
        if (File.Exists(Path.Combine(setupScripts, "SetupComplete.cmd")) ||
            File.Exists(Path.Combine(setupScripts, "BISO-InstallApps.ps1")))
            throw new InvalidOperationException("The source already contains a SetupComplete.cmd or BISO installer script. BISO will not overwrite or chain an existing setup script.");

        var duplicateNames = installers
            .GroupBy(installer => installer.FileName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateNames is not null)
            throw new InvalidOperationException($"More than one installer is named '{duplicateNames.Key}'. Rename one file before integration.");

        foreach (var installer in installers)
        {
            var extension = Path.GetExtension(installer.FileName);
            if (!extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".msi", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Unsupported installer type '{extension}'. This adapter supports EXE and MSI installers only.");
            if (!File.Exists(installer.SourcePath))
                throw new FileNotFoundException("An installer file no longer exists.", installer.SourcePath);
            if (string.IsNullOrWhiteSpace(installer.FileName) ||
                installer.FileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InvalidOperationException("An installer has an invalid file name.");
        }

        try
        {
            CopyDirectory(source, output, cancellationToken);

            var appDirectory = Path.Combine(output, "sources", "$OEM$", "$1", "BISO", "Apps");
            var scriptsDirectory = Path.Combine(output, "sources", "$OEM$", "$$", "Setup", "Scripts");
            Directory.CreateDirectory(appDirectory);
            Directory.CreateDirectory(scriptsDirectory);

            var records = new List<IntegratedInstaller>();
            foreach (var installer in installers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var destination = Path.Combine(appDirectory, installer.FileName);
                if (File.Exists(destination))
                    throw new IOException($"The setup media already contains an app named '{installer.FileName}' in the BISO app folder.");
                File.Copy(installer.SourcePath, destination);
                using var stream = File.OpenRead(destination);
                var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
                records.Add(new IntegratedInstaller(installer.FileName, installer.Arguments, hash));
            }

            var manifest = new ProgramIntegrationManifest(
                "BISO Program Integrator",
                "Windows Setup $OEM$ / SetupComplete (Vista and newer)",
                DateTimeOffset.UtcNow,
                Path.GetFileName(source),
                records);
            File.WriteAllText(
                Path.Combine(output, "sources", "$OEM$", "BISO-ProgramIntegrator.json"),
                JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(false));

            File.WriteAllText(Path.Combine(scriptsDirectory, "BISO-InstallApps.ps1"), CreatePowerShellScript(records), new UTF8Encoding(true));
            File.WriteAllText(
                Path.Combine(scriptsDirectory, "SetupComplete.cmd"),
                "@echo off\r\n" +
                "powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"%WINDIR%\\Setup\\Scripts\\BISO-InstallApps.ps1\"\r\n" +
                "exit /b 0\r\n",
                new UTF8Encoding(false));

            return output;
        }
        catch
        {
            try
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, recursive: true);
            }
            catch
            {
                // Preserve the original failure; partial output remains clearly at the reported path.
            }
            throw;
        }
    }

    private static void CopyDirectory(string source, string destination, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(destination);

        foreach (var file in Directory.EnumerateFiles(source))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var info = new FileInfo(file);
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"Reparse-point files are not supported in setup media: {file}");
            File.Copy(file, Path.Combine(destination, info.Name));
        }

        foreach (var directory in Directory.EnumerateDirectories(source))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var info = new DirectoryInfo(directory);
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"Reparse-point directories are not supported in setup media: {directory}");
            CopyDirectory(directory, Path.Combine(destination, info.Name), cancellationToken);
        }
    }

    private static string CreatePowerShellScript(IReadOnlyList<IntegratedInstaller> installers)
    {
        var builder = new StringBuilder();
        builder.AppendLine("$ErrorActionPreference = 'Continue'");
        builder.AppendLine("$log = Join-Path $env:WINDIR 'Setup\\Scripts\\BISO-InstallApps.log'");
        builder.AppendLine("Start-Transcript -Path $log -Append");
        builder.AppendLine("$appRoot = Join-Path $env:SystemDrive 'BISO\\Apps'");
        builder.AppendLine();
        foreach (var installer in installers)
        {
            var file = EscapePowerShell(installer.FileName);
            var args = EscapePowerShell(installer.Arguments);
            builder.AppendLine($"$installer = Join-Path $appRoot '{file}'");
            builder.AppendLine($"if (Test-Path -LiteralPath $installer) {{");
            builder.AppendLine($"    Write-Output 'Launching {file}'");
            if (Path.GetExtension(installer.FileName).Equals(".msi", StringComparison.OrdinalIgnoreCase))
                builder.AppendLine($"    $process = Start-Process -FilePath (Join-Path $env:WINDIR 'System32\\msiexec.exe') -ArgumentList ('/i \"' + $installer + '\" {args}') -Wait -PassThru");
            else
                builder.AppendLine($"    $process = Start-Process -FilePath $installer -ArgumentList '{args}' -Wait -PassThru");
            builder.AppendLine("    Write-Output (\"Exit code: {0}\" -f $process.ExitCode)");
            builder.AppendLine("} else {");
            builder.AppendLine($"    Write-Output 'Missing installer: {file}'");
            builder.AppendLine("}");
            builder.AppendLine();
        }
        builder.AppendLine("Stop-Transcript");
        return builder.ToString();
    }

    private static string EscapePowerShell(string value) => value.Replace("'", "''", StringComparison.Ordinal);
}
