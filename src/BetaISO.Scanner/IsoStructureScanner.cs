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

    private readonly IReadOnlyCollection<EligibilityRule> _rules;
    private readonly WimMetadataReader _metadataReader = new();
    private readonly OfflineRegistryReader _registryReader = new();

    public IsoStructureScanner(IReadOnlyCollection<EligibilityRule>? rules = null) =>
        _rules = rules ?? [];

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
                    Directory.EnumerateFiles(fullPath, name, SearchOption.AllDirectories))
                .Concat(Directory.EnumerateFiles(fullPath, "install*.swm", SearchOption.AllDirectories))
                .Select(file => Path.GetRelativePath(fullPath, file).Replace('\\', '/'))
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
        var images = new List<BuildInfo>();
        var imageSet = SelectInstallImageSet(found);
        string? temporaryDirectory = null;
        string? temporaryWim = null;

        try
        {
            string? imagePath = null;
            if (imageSet.Count > 0)
            {
                if (kind == MediaKind.ExtractedDirectory)
                {
                    imagePath = Path.Combine(fullPath, imageSet[0].Replace('/', Path.DirectorySeparatorChar));
                    if (imageSet[0].EndsWith(".swm", StringComparison.OrdinalIgnoreCase))
                    {
                        temporaryDirectory = CreateTempDirectory();
                        var splitFiles = new List<string>();
                        foreach (var entry in imageSet)
                        {
                            var source = Path.Combine(fullPath, entry.Replace('/', Path.DirectorySeparatorChar));
                            var target = Path.Combine(temporaryDirectory, Path.GetFileName(entry));
                            File.Copy(source, target, overwrite: true);
                            splitFiles.Add(target);
                        }
                        imagePath = await JoinSplitWimAsync(splitFiles, temporaryDirectory, cancellationToken);
                    }
                }
                else
                {
                    temporaryDirectory = CreateTempDirectory();
                    if (imageSet[0].EndsWith(".swm", StringComparison.OrdinalIgnoreCase))
                    {
                        var splitFiles = new List<string>();
                        foreach (var entry in imageSet)
                        {
                            var target = Path.Combine(temporaryDirectory, Path.GetFileName(entry));
                            await ExtractIsoEntryAsync(fullPath, entry, target, cancellationToken);
                            splitFiles.Add(target);
                        }
                        imagePath = await JoinSplitWimAsync(splitFiles, temporaryDirectory, cancellationToken);
                    }
                    else
                    {
                        temporaryWim = Path.Combine(temporaryDirectory, Path.GetFileName(imageSet[0]));
                        await ExtractIsoEntryAsync(fullPath, imageSet[0], temporaryWim, cancellationToken);
                        imagePath = temporaryWim;
                    }
                }
            }

            if (imagePath is not null)
            {
                try
                {
                    var metadata = await _metadataReader.ReadAsync(imagePath, cancellationToken);
                    if (metadata.Count == 0)
                        warnings.Add("The image container was readable, but it contains no image metadata records.");

                    for (var i = 0; i < metadata.Count; i++)
                    {
                        var build = metadata[i];
                        try
                        {
                            var registry = await _registryReader.ReadAsync(imagePath, i + 1, cancellationToken);
                            if (registry is not null)
                            {
                                if (registry.BuildNumber is not null && build.BuildNumber is not null &&
                                    registry.BuildNumber != build.BuildNumber)
                                    warnings.Add($"Image {i + 1}: WIM XML build {build.BuildNumber} conflicts with offline registry build {registry.BuildNumber}; registry value was preferred.");

                                if (!string.IsNullOrWhiteSpace(registry.ProductName) &&
                                    !string.Equals(registry.ProductName, build.ProductName, StringComparison.OrdinalIgnoreCase))
                                    warnings.Add($"Image {i + 1}: WIM product '{build.ProductName}' differs from offline registry product '{registry.ProductName}'; registry value was preferred.");

                                var product = !string.IsNullOrWhiteSpace(registry.ProductName)
                                    ? registry.ProductName!
                                    : !string.IsNullOrWhiteSpace(registry.EditionId) ? registry.EditionId! : build.ProductName;
                                var version = Version.TryParse(registry.CurrentVersion, out var parsed)
                                    ? parsed
                                    : build.Version;
                                var buildNumber = registry.BuildNumber ?? build.BuildNumber;
                                build = build with
                                {
                                    ProductName = product,
                                    Version = version is not null && buildNumber is not null
                                        ? new Version(version.Major, version.Minor, buildNumber)
                                        : version,
                                    BuildNumber = buildNumber,
                                    Evidence = build.Evidence.Concat([
                                        $"Offline SOFTWARE hive: ProductName={registry.ProductName ?? "n/a"}; " +
                                        $"EditionID={registry.EditionId ?? "n/a"}; BuildLabEx={registry.BuildLab ?? "n/a"}."
                                    ]).ToArray()
                                };
                            }
                        }
                        catch (Exception ex) when (ex is InvalidOperationException or IOException or System.ComponentModel.Win32Exception or System.Xml.XmlException)
                        {
                            warnings.Add($"Registry verification for image {i + 1} was unavailable: {ex.Message}");
                        }

                        var status = new EligibilityValidator().Validate(build, _rules);
                        var classification = status switch
                        {
                            EligibilityStatus.Eligible => _rules.Single(rule =>
                                rule.BuildNumber == build.BuildNumber &&
                                string.Equals(rule.ProductFamily, build.ProductName, StringComparison.OrdinalIgnoreCase)).Classification,
                            EligibilityStatus.Rejected => _rules.FirstOrDefault(rule =>
                                rule.BuildNumber == build.BuildNumber &&
                                string.Equals(rule.ProductFamily, build.ProductName, StringComparison.OrdinalIgnoreCase))?.Classification
                                ?? ReleaseClassification.Unknown,
                            _ => ReleaseClassification.Unknown
                        };
                        images.Add(build with { Classification = classification });
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException or IOException or System.ComponentModel.Win32Exception or System.Xml.XmlException)
                {
                    warnings.Add($"Image metadata inspection unavailable: {ex.Message}");
                }
            }
            else
            {
                warnings.Add("No install image was found; boot.wim was used as a metadata fallback when available.");
            }
        }
        finally
        {
            if (temporaryDirectory is not null)
            {
                try { Directory.Delete(temporaryDirectory, recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        if (_rules.Count == 0)
            warnings.Add("The build database contains no verified rules. Eligibility will remain Unverified.");
        warnings.Add("Build classification is based on exact build and product-family matches; missing or conflicting rules are never accepted.");

        return CreateResult(fullPath, kind, found, images, warnings);
    }

    private static List<string> SelectInstallImageSet(string[] found)
    {
        var wim = found.FirstOrDefault(file => file.EndsWith("install.wim", StringComparison.OrdinalIgnoreCase));
        if (wim is not null) return [wim];

        var esd = found.FirstOrDefault(file => file.EndsWith("install.esd", StringComparison.OrdinalIgnoreCase));
        if (esd is not null) return [esd];

        var split = found.Where(file =>
                string.Equals(Path.GetFileName(file), "install.swm", StringComparison.OrdinalIgnoreCase) ||
                (Path.GetFileName(file).StartsWith("install", StringComparison.OrdinalIgnoreCase) &&
                 Path.GetExtension(file).Equals(".swm", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(file => file, StringComparer.OrdinalIgnoreCase).ToList();

        return split;
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"biso-scan-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static async Task<string> JoinSplitWimAsync(
        IReadOnlyList<string> splitFiles, string directory, CancellationToken cancellationToken)
    {
        if (splitFiles.Count == 0)
            throw new InvalidOperationException("No split WIM parts were supplied.");
        if (splitFiles.Count == 1)
            return splitFiles[0];

        var wimlib = Environment.GetEnvironmentVariable("BISO_WIMLIB_PATH");
        if (string.IsNullOrWhiteSpace(wimlib)) wimlib = "wimlib-imagex";
        var output = Path.Combine(directory, "joined-install.wim");
        var start = new ProcessStartInfo
        {
            FileName = wimlib,
            UseShellExecute = false,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("join");
        start.ArgumentList.Add(splitFiles[0]);
        start.ArgumentList.Add(output);
        if (splitFiles.Count > 1)
            start.ArgumentList.Add($"--ref={Path.Combine(directory, "install*.swm")}");

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Could not start wimlib-imagex to join split WIM parts.");
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var error = await errorTask;
        if (process.ExitCode != 0 || !File.Exists(output))
            throw new InvalidOperationException($"Could not join split WIM files. {error}".Trim());
        return output;
    }

    private static async Task<string[]> ListIsoFilesAsync(string isoPath, CancellationToken cancellationToken)
    {
        var sevenZip = Environment.GetEnvironmentVariable("BISO_7Z_PATH");
        if (string.IsNullOrWhiteSpace(sevenZip)) sevenZip = "7z.exe";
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
                .Where(entry => InterestingNames.Any(name => entry.EndsWith(name, StringComparison.OrdinalIgnoreCase)) ||
                    (Path.GetFileName(entry).StartsWith("install", StringComparison.OrdinalIgnoreCase) &&
                     Path.GetExtension(entry).Equals(".swm", StringComparison.OrdinalIgnoreCase)))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException("7-Zip was not found. Install it or set BISO_7Z_PATH to 7z.exe.", ex);
        }
    }

    private static async Task ExtractIsoEntryAsync(
        string isoPath, string entryPath, string destination, CancellationToken cancellationToken)
    {
        var sevenZip = Environment.GetEnvironmentVariable("BISO_7Z_PATH");
        if (string.IsNullOrWhiteSpace(sevenZip)) sevenZip = "7z.exe";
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
            ?? throw new InvalidOperationException("Could not start 7-Zip to extract the image.");
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await using (var output = File.Create(destination))
            await process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var error = await errorTask;
        if (process.ExitCode != 0 || new FileInfo(destination).Length == 0)
            throw new InvalidOperationException($"7-Zip could not extract {entryPath}. {error}".Trim());
    }

    private static ScanResult CreateResult(
        string path, MediaKind kind, string[] found, List<BuildInfo> images, List<string> warnings)
    {
        var hasBoot = found.Any(file => file.EndsWith("boot.wim", StringComparison.OrdinalIgnoreCase));
        var hasInstall = found.Any(file =>
            file.EndsWith("install.wim", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith("install.esd", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith(".swm", StringComparison.OrdinalIgnoreCase));

        var statuses = images.Select(build => new EligibilityValidator().Validate(build, _rules)).ToArray();
        var eligibility = statuses.Length == 0 ? EligibilityStatus.Unverified
            : statuses.Any(status => status == EligibilityStatus.Rejected) ? EligibilityStatus.Rejected
            : statuses.All(status => status == EligibilityStatus.Eligible) ? EligibilityStatus.Eligible
            : EligibilityStatus.Unverified;

        var summary = images.Count == 0
            ? "Structure inspection completed. Build identity remains unverified."
            : $"Detected {images.Count} image(s). Beta eligibility: {eligibility}.";
        return new ScanResult(path, kind, hasBoot, hasInstall, found,
            images.FirstOrDefault(), images, eligibility, warnings, summary);
    }
}
