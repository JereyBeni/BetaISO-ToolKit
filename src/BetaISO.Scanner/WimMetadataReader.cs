using System.Diagnostics;
using System.Xml.Linq;
using BetaISO.Core;

namespace BetaISO.Scanner;

internal sealed class WimMetadataReader
{
    public async Task<BuildInfo?> ReadAsync(string imagePath, CancellationToken cancellationToken)
    {
        var executable = Environment.GetEnvironmentVariable("BISO_WIMLIB_PATH");
        if (string.IsNullOrWhiteSpace(executable))
            executable = "wimlib-imagex";

        var xmlPath = Path.Combine(Path.GetTempPath(), $"biso-wim-{Guid.NewGuid():N}.xml");
        try
        {
            var start = new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            start.ArgumentList.Add("info");
            start.ArgumentList.Add(imagePath);
            start.ArgumentList.Add("--xml");
            start.ArgumentList.Add(xmlPath);

            using var process = Process.Start(start)
                ?? throw new InvalidOperationException("Could not start wimlib-imagex.");
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            var error = await errorTask;

            if (process.ExitCode != 0 || !File.Exists(xmlPath))
                throw new InvalidOperationException($"wimlib-imagex could not read WIM metadata. {error}".Trim());

            var document = XDocument.Load(xmlPath);
            var image = document.Root?.Element("IMAGE");
            if (image is null)
                return null;

            string? Get(string name) => image.Element(name)?.Value.Trim();
            var major = ParseInt(image.Element("VERSION")?.Element("MAJOR")?.Value);
            var minor = ParseInt(image.Element("VERSION")?.Element("MINOR")?.Value);
            var build = ParseInt(image.Element("VERSION")?.Element("BUILD")?.Value);
            Version? version = major is not null && minor is not null
                ? new Version(major.Value, minor.Value, build ?? 0)
                : null;

            var product = Get("PRODUCTNAME");
            if (string.IsNullOrWhiteSpace(product))
                product = Get("EDITIONID") ?? "Unknown Windows image";

            var architecture = Get("ARCH");
            return new BuildInfo(
                product,
                Get("DISPLAYNAME"),
                version,
                build,
                architecture,
                ReleaseClassification.Unknown,
                ["Read from WIM image metadata (wimlib-imagex)."]);
        }
        finally
        {
            try { if (File.Exists(xmlPath)) File.Delete(xmlPath); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static int? ParseInt(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : null;
}
