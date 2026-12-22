using System.Diagnostics;
using System.Text.RegularExpressions;

namespace BetaISO.Scanner;

internal sealed class OfflineRegistryReader
{
    public async Task<RegistryBuildMetadata?> ReadAsync(
        string imagePath, int imageIndex, CancellationToken cancellationToken)
    {
        var wimlib = Environment.GetEnvironmentVariable("BISO_WIMLIB_PATH");
        if (string.IsNullOrWhiteSpace(wimlib))
            wimlib = "wimlib-imagex";

        var hivex = Environment.GetEnvironmentVariable("BISO_HIVEXREGEDIT_PATH");
        if (string.IsNullOrWhiteSpace(hivex))
            hivex = "hivexregedit";

        var directory = Path.Combine(Path.GetTempPath(), $"biso-reg-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var hive = Path.Combine(directory, "Windows", "System32", "config", "SOFTWARE");
        try
        {
            var extract = new ProcessStartInfo
            {
                FileName = wimlib,
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            extract.ArgumentList.Add("extract");
            extract.ArgumentList.Add(imagePath);
            extract.ArgumentList.Add(imageIndex.ToString());
            extract.ArgumentList.Add("Windows/System32/config/SOFTWARE");
            extract.ArgumentList.Add($"--dest-dir={directory}");

            using (var process = Process.Start(extract)
                ?? throw new InvalidOperationException("Could not start wimlib-imagex for offline registry extraction."))
            {
                var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);
                var error = await errorTask;
                if (process.ExitCode != 0 || !File.Exists(hive))
                    throw new InvalidOperationException($"Could not extract the offline SOFTWARE hive. {error}".Trim());
            }

            var export = new ProcessStartInfo
            {
                FileName = hivex,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            export.ArgumentList.Add("--export");
            export.ArgumentList.Add(hive);
            export.ArgumentList.Add(@"\Microsoft\Windows NT\CurrentVersion");

            using var reader = Process.Start(export)
                ?? throw new InvalidOperationException("Could not start hivexregedit.");
            var outputTask = reader.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorRead = reader.StandardError.ReadToEndAsync(cancellationToken);
            await reader.WaitForExitAsync(cancellationToken);
            var output = await outputTask;
            var errorText = await errorRead;
            if (reader.ExitCode != 0)
                throw new InvalidOperationException($"hivexregedit could not read the SOFTWARE hive. {errorText}".Trim());

            string? Get(string name)
            {
                var match = Regex.Match(output,
                    "^\\s*\"" + Regex.Escape(name) + "\"=(?:\\\"([^\\\"]*)\\\"|dword:([0-9a-fA-F]+))",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase);
                if (!match.Success) return null;
                if (match.Groups[1].Success) return match.Groups[1].Value;
                return Convert.ToInt64(match.Groups[2].Value, 16).ToString();
            }

            return new RegistryBuildMetadata(
                Get("ProductName"),
                Get("EditionID"),
                Get("CurrentVersion"),
                ParseInt(Get("CurrentBuildNumber")) ?? ParseInt(Get("CurrentBuild")),
                Get("BuildLabEx"),
                Get("InstallationType"));
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static int? ParseInt(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : null;
}

internal sealed record RegistryBuildMetadata(
    string? ProductName,
    string? EditionId,
    string? CurrentVersion,
    int? BuildNumber,
    string? BuildLab,
    string? InstallationType);
