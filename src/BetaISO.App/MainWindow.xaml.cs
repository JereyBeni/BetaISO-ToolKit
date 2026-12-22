using System.Windows;
using Microsoft.Win32;
using BetaISO.Scanner;

namespace BetaISO.App;

public partial class MainWindow : Window
{
    private readonly IsoStructureScanner _scanner = new();

    public MainWindow() => InitializeComponent();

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

    private async Task ScanAsync(string path)
    {
        SelectIsoButton.IsEnabled = false;
        SelectFolderButton.IsEnabled = false;
        SourceText.Text = path;
        ReportText.Text = "Inspecting media structure...";
        try
        {
            var result = await _scanner.ScanAsync(path);
            var lines = new List<string>
            {
                $"SOURCE: {result.SourcePath}",
                $"MEDIA TYPE: {result.MediaKind}",
                $"BOOT IMAGE FOUND: {result.HasBootImage}",
                $"INSTALL IMAGE FOUND: {result.HasInstallImage}",
                $"ELIGIBILITY: {result.Eligibility}",
                $"PRODUCT: {result.Build?.ProductName ?? "Not detected"}",
                $"VERSION: {result.Build?.Version?.ToString() ?? "Not detected"}",
                $"BUILD NUMBER: {result.Build?.BuildNumber?.ToString() ?? "Not detected"}",
                $"ARCHITECTURE: {result.Build?.Architecture ?? "Not detected"}",
                "",
                "DISCOVERED FILES:"
            };
            lines.AddRange(result.DiscoveredFiles.Count == 0
                ? ["(No recognized setup files found)"]
                : result.DiscoveredFiles.Select(file => $"  - {file}"));
            lines.Add("");
            lines.Add("WARNINGS:");
            lines.AddRange(result.Warnings.Select(warning => $"  ! {warning}"));
            lines.Add("");
            lines.Add(result.Summary);
            ReportText.Text = string.Join(Environment.NewLine, lines);
        }
        catch (Exception ex)
        {
            ReportText.Text = $"SCAN FAILED{Environment.NewLine}{Environment.NewLine}{ex.Message}";
        }
        finally
        {
            SelectIsoButton.IsEnabled = true;
            SelectFolderButton.IsEnabled = true;
        }
    }
}
