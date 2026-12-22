using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;
using BetaISO.Core;
using BetaISO.Scanner;

namespace BetaISO.App;

public partial class MainWindow : Window
{
    private readonly IsoStructureScanner _scanner;
    private CancellationTokenSource? _scanCancellation;
    private ScanResult? _lastResult;

    public MainWindow()
    {
        InitializeComponent();
        var databasePath = Path.Combine(AppContext.BaseDirectory, "database", "builds.json");
        try
        {
            var database = BuildDatabase.Load(databasePath);
            _scanner = new IsoStructureScanner(database.Rules);
        }
        catch (Exception ex)
        {
            _scanner = new IsoStructureScanner();
            ReportText.Text = $"BUILD DATABASE ERROR{Environment.NewLine}{ex.Message}{Environment.NewLine}All scans will remain Unverified.";
        }
    }

    private async void SelectIso_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Windows beta ISO",
            Filter = "ISO images (*.iso)|*.iso|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog() == true)
            await ScanAsync(dialog.FileName);
    }

    private async void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select extracted Windows setup folder" };
        if (dialog.ShowDialog() == true)
            await ScanAsync(dialog.FolderName);
    }

    private void CancelScan_Click(object sender, RoutedEventArgs e) =>
        _scanCancellation?.Cancel();

    private void ExportText_Click(object sender, RoutedEventArgs e)
    {
        if (_lastResult is null) return;
        var dialog = new SaveFileDialog
        {
            Title = "Export BISO scan report",
            Filter = "Text report (*.txt)|*.txt",
            FileName = "BISO-scan-report.txt",
            AddExtension = true
        };
        if (dialog.ShowDialog() == true)
            File.WriteAllText(dialog.FileName, ReportText.Text);
    }

    private void ExportJson_Click(object sender, RoutedEventArgs e)
    {
        if (_lastResult is null) return;
        var dialog = new SaveFileDialog
        {
            Title = "Export BISO scan data",
            Filter = "JSON report (*.json)|*.json",
            FileName = "BISO-scan-report.json",
            AddExtension = true
        };
        if (dialog.ShowDialog() == true)
        {
            var json = JsonSerializer.Serialize(_lastResult, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(dialog.FileName, json);
        }
    }

    private void ProgramIntegrator_Click(object sender, RoutedEventArgs e)
    {
        var window = new ProgramIntegratorWindow { Owner = this };
        window.ShowDialog();
    }

    private async Task ScanAsync(string path)
    {
        _scanCancellation?.Dispose();
        _scanCancellation = new CancellationTokenSource();
        var token = _scanCancellation.Token;
        _lastResult = null;
        SelectIsoButton.IsEnabled = false;
        SelectFolderButton.IsEnabled = false;
        CancelScanButton.IsEnabled = true;
        ExportTextButton.IsEnabled = false;
        ExportJsonButton.IsEnabled = false;
        SourceText.Text = $"Scanning: {path}";
        ReportText.Text = "Inspecting media structure and image metadata...";

        try
        {
            var result = await _scanner.ScanAsync(path, token);
            _lastResult = result;
            var lines = new List<string>
            {
                $"SOURCE: {result.SourcePath}",
                $"MEDIA TYPE: {result.MediaKind}",
                $"BOOT IMAGE FOUND: {result.HasBootImage}",
                $"INSTALL IMAGE FOUND: {result.HasInstallImage}",
                $"ELIGIBILITY: {result.Eligibility}",
                "",
                $"IMAGE RECORDS: {result.Images.Count}"
            };

            for (var i = 0; i < result.Images.Count; i++)
            {
                var image = result.Images[i];
                lines.Add("");
                lines.Add($"IMAGE {i + 1}: {image.Codename ?? image.ProductName}");
                lines.Add($"  PRODUCT: {image.ProductName}");
                lines.Add($"  VERSION: {image.Version?.ToString() ?? "Not detected"}");
                lines.Add($"  BUILD: {image.BuildNumber?.ToString() ?? "Not detected"}");
                lines.Add($"  ARCHITECTURE: {image.Architecture ?? "Not detected"}");
                lines.Add($"  CLASSIFICATION: {image.Classification}");
                lines.Add("  EVIDENCE:");
                lines.AddRange(image.Evidence.Select(item => $"    - {item}"));
            }

            lines.Add("");
            lines.Add("DISCOVERED FILES:");
            lines.AddRange(result.DiscoveredFiles.Count == 0
                ? ["(No recognized setup files found)"]
                : result.DiscoveredFiles.Select(file => $"  - {file}"));
            lines.Add("");
            lines.Add("WARNINGS:");
            lines.AddRange(result.Warnings.Select(warning => $"  ! {warning}"));
            lines.Add("");
            lines.Add(result.Summary);
            ReportText.Text = string.Join(Environment.NewLine, lines);
            SourceText.Text = $"Scan complete: {path}";
            ExportTextButton.IsEnabled = true;
            ExportJsonButton.IsEnabled = true;
        }
        catch (OperationCanceledException)
        {
            SourceText.Text = "Scan cancelled";
            ReportText.Text = "The scan was cancelled. The source media was not modified.";
        }
        catch (Exception ex)
        {
            SourceText.Text = $"Scan failed: {path}";
            ReportText.Text = $"SCAN FAILED{Environment.NewLine}{Environment.NewLine}{ex.Message}";
        }
        finally
        {
            CancelScanButton.IsEnabled = false;
            SelectIsoButton.IsEnabled = true;
            SelectFolderButton.IsEnabled = true;
            _scanCancellation?.Dispose();
            _scanCancellation = null;
        }
    }
}
