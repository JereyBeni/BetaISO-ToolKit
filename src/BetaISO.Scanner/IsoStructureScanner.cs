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

    private readonly WimMetadataReader _metadataReader = new();

    public async Task<ScanResult> ScanAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ArgumentException("A source path is required.", nameof(sourcePath));

        var fullPath = Path.GetFullPath(sourcePath);
        string[] found;
        MediaKind kind;

        if (Directory.Exists(fullPath))
        {
            found = InterestingNames.SelectMany(name =>
                Directory.EnumerateFiles(fullPath, name, SearchOption.AllDirectories)
                    .Select(file => Path.GetRelativePath(fullPath, file).Replace('\\', '/')))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            kind = MediaKind.ExtractedDirectory;
        }
        else
        {
            if (!File.Exists(fullPath) || !string.Equals(Path.GetExtension(fullPath), ".iso", StringComparison.OrdinalIgnoreCase))
                throw new FileNotFoundException("Select an existing ISO file or extracted installation directory.", fullPath);

            found = await ListIsoFilesAsync(fullPath, cancellationToken);
            kind = MediaKind.Iso;
        }

        var warnings = new List<string>();
        BuildInfo? build = null;
        var wimEntry = found.FirstOrDefault(file =>
            file.EndsWith("install.wim", StringComparison.OrdinalIgnoreCase))
            ?? found.FirstOrDefault(file => file.EndsWith("boot.wim", StringComparison.OrdinalIgnoreCase));

        if (wimEntry is not null)
        {
            string? temporaryWim = null;
            try
            {
                var wimPath = kind == MediaKind.ExtractedDirectory
                    ? Path.Combine(fullPath, wimEntry.Replace('/', Path.DirectorySeparatorChar))
                    : null;

                if (wimPath is null)
                {
                    temporaryWim = Path.Combine(Path.GetTempPath(), $"biso-{Guid.NewGuid():N}.wim");
                    await ExtractIsoEntryAsync(fullPath, wimEntry, temporaryWim, cancellationToken);
                    wimPath = temporaryWim;
                }

                build = await _metadataReader.ReadAsync(wimPath, cancellationToken);
                if (build is null)
                    warnings.Add("WIM metadata was readable, but no image metadata record was found.");
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
            {
                warnings.Add($"WIM metadata inspection unavailable: {ex.Message}");
            }
            finally
            {
                if (temporaryWim is not null)
                {
                    try { File.Delete(temporaryWim); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
        else
        {
            warnings.Add("No install.wim or boot.wim was found. ESD and split-WIM metadata inspection is not implemented yet.");
        }

        warnings.Add("Build identity is not classified as beta until it matches an evidence-backed rule in the build database.");
        return CreateResult(fullPath, kind, found, build, warnings);
    }

    private static async Task<string[]> ListIsoFilesAsync(string isoPath, CancellationToken cancellationToken)
    {
        var sevenZip = Environment.GetEnvironmentVariable("BISO_7Z_PATH");
        if (string.IsNullOrWhiteSpace(sevenZip))
            sevenZip = "7z.exe";

        var start = new ProcessStartInfo
        {
            FileName = sevenZip,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("l");
        start.ArgumentList.Add("-slt");
        start.ArgumentList.Add(isoPath);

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

            return output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                .Where(line => line.StartsWith("Path = ", StringComparison.OrdinalIgnoreCase))
                .Select(line => line[7..].Replace('\\', '/'))
                .Where(entry => InterestingNames.Any(name => entry.EndsWith(name, StringComparison.OrdinalIgnoreCase)))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException(
                "7-Zip was not found. Install 7-Zip or set BISO_7Z_PATH to the full path of 7z.exe.", ex);
        }
    }

    private static async Task ExtractIsoEntryAsync(
        string isoPath, string entryPath, string destination, CancellationToken cancellationToken)
    {
        var sevenZip = Environment.GetEnvironmentVariable("BISO_7Z_PATH");
        if (string.IsNullOrWhiteSpace(sevenZip))
            sevenZip = "7z.exe";

        var start = new ProcessStartInfo
        {
            FileName = sevenZip,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("e");
        start.ArgumentList.Add("-so");
        start.ArgumentList.Add(isoPath);
        start.ArgumentList.Add(entryPath);

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Could not start 7-Zip to extract the WIM.");
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await using (var output = File.Create(destination))
            await process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var error = await errorTask;

        if (process.ExitCode != 0 || new FileInfo(destination).Length == 0)
            throw new InvalidOperationException($"7-Zip could not extract {entryPath}. {error}".Trim());
    }

    private static ScanResult CreateResult(
        string path, MediaKind kind, string[] found, BuildInfo? build, List<string> warnings)
    {
        var hasBoot = found.Any(file => file.EndsWith("boot.wim", StringComparison.OrdinalIgnoreCase));
        var hasInstall = found.Any(file =>
            file.EndsWith("install.wim", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith("install.esd", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith("install.swm", StringComparison.OrdinalIgnoreCase));

        var summary = build is null
            ? "Structure inspection completed. Build identity remains unverified."
            : $"WIM metadata found: {build.ProductName}, build {build.BuildNumber?.ToString() ?? "unknown"}. Beta eligibility remains unverified.";

        return new ScanResult(path, kind, hasBoot, hasInstall, found, build,
            EligibilityStatus.Unverified, warnings, summary);
    }
}
