using System.Diagnostics;
using BetaISO.Core;

namespace BetaISO.Scanner;

public sealed class IsoStructureScanner : IIsoScanner
{
    private static readonly string[] InterestingNames =
    [
        "boot.wim", "install.wim", "install.esd", "install.swm",
        "setup.exe", "autorun.inf", "setupldr.bin", "winnt.sif"
    ];

    public async Task<ScanResult> ScanAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ArgumentException("A source path is required.", nameof(sourcePath));

        var fullPath = Path.GetFullPath(sourcePath);
        if (Directory.Exists(fullPath))
        {
            var found = InterestingNames.SelectMany(name =>
                Directory.EnumerateFiles(fullPath, name, SearchOption.AllDirectories)
                    .Select(file => Path.GetRelativePath(fullPath, file).Replace('\\', '/')))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

            return CreateResult(fullPath, MediaKind.ExtractedDirectory, found);
        }

        if (!File.Exists(fullPath) || !string.Equals(Path.GetExtension(fullPath), ".iso", StringComparison.OrdinalIgnoreCase))
            throw new FileNotFoundException("Select an existing ISO file or extracted installation directory.", fullPath);

        var sevenZip = Environment.GetEnvironmentVariable("BISO_7Z_PATH");
        if (string.IsNullOrWhiteSpace(sevenZip))
            sevenZip = "7z.exe";

        var start = new ProcessStartInfo
        {
            FileName = sevenZip,
            Arguments = $"l -slt \\"{fullPath}\\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(start)
                ?? throw new InvalidOperationException("Could not start 7-Zip.");
            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            var output = await outputTask;
            var error = await errorTask;
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"7-Zip could not inspect the ISO. {error}".Trim());

            var found = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                .Where(line => line.StartsWith("Path = ", StringComparison.OrdinalIgnoreCase))
                .Select(line => line[7..].Replace('\\', '/'))
                .Where(path => InterestingNames.Any(name => path.EndsWith(name, StringComparison.OrdinalIgnoreCase)))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

            return CreateResult(fullPath, MediaKind.Iso, found);
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException(
                "7-Zip was not found. Install 7-Zip or set BISO_7Z_PATH to the full path of 7z.exe.", ex);
        }
    }

    private static ScanResult CreateResult(string path, MediaKind kind, string[] found)
    {
        var hasBoot = found.Any(file => file.EndsWith("boot.wim", StringComparison.OrdinalIgnoreCase));
        var hasInstall = found.Any(file =>
            file.EndsWith("install.wim", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith("install.esd", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith("install.swm", StringComparison.OrdinalIgnoreCase));

        return new ScanResult(path, kind, hasBoot, hasInstall, found, null,
            EligibilityStatus.Unverified,
            ["Structure inspection only. Build identity has not yet been verified from image metadata."],
            "Inspection completed. Beta eligibility remains unverified.");
    }
}
