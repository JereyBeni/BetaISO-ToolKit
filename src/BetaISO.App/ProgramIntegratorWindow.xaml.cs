using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace BetaISO.App;

public partial class ProgramIntegratorWindow : Window
{
    private readonly ObservableCollection<InstallerEntry> _installers = [];

    public ProgramIntegratorWindow()
    {
        InitializeComponent();
        InstallerGrid.ItemsSource = _installers;
    }

    private void BrowseSource_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select extracted Windows setup root" };
        if (dialog.ShowDialog() == true)
            SourcePathText.Text = dialog.FolderName;
    }

    private void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select parent folder for integrated output" };
        if (dialog.ShowDialog() == true)
            OutputParentText.Text = dialog.FolderName;
    }

    private void AddInstallers_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select application installers",
            Filter = "Installer files (*.exe;*.msi;*.msix;*.appx)|*.exe;*.msi;*.msix;*.appx|All files (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true
        };
        if (dialog.ShowDialog() != true) return;

        foreach (var path in dialog.FileNames)
        {
            if (_installers.Any(item => string.Equals(item.SourcePath, path, StringComparison.OrdinalIgnoreCase)))
                continue;
            _installers.Add(new InstallerEntry { SourcePath = path });
        }
    }

    private async void Integrate_Click(object sender, RoutedEventArgs e)
    {
        InstallerGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Cell, true);
        InstallerGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);

        if (string.IsNullOrWhiteSpace(SourcePathText.Text) || !Directory.Exists(SourcePathText.Text))
        {
            MessageBox.Show(this, "Choose a valid extracted Windows setup folder.", "BISO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(OutputParentText.Text) || !Directory.Exists(OutputParentText.Text))
        {
            MessageBox.Show(this, "Choose an existing output parent folder.", "BISO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var name = OutputNameText.Text.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name is "." or "..")
        {
            MessageBox.Show(this, "Enter a valid output folder name.", "BISO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_installers.Count == 0)
        {
            MessageBox.Show(this, "Add at least one installer.", "BISO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var output = Path.Combine(OutputParentText.Text, name);
        var confirm = MessageBox.Show(this,
            $"BISO will copy the complete setup folder to:\n{output}\n\nIt will add your installers and a SetupComplete script to the copy. The source folder will not be changed. Continue?",
            "Confirm integration", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        IntegrateButton.IsEnabled = false;
        StatusText.Text = "Copying setup media and preparing integration files...";
        try
        {
            var result = await ProgramIntegrator.IntegrateAsync(SourcePathText.Text, output, _installers.ToArray());
            StatusText.Text = $"Created: {result}";
            MessageBox.Show(this,
                $"Integrated setup copy created successfully.\n\nOutput: {result}\n\nWindows Setup will run the installers after setup completes. Review the generated manifest and test the media in a virtual machine before using it on a real PC.",
                "BISO integration complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Integration failed.";
            MessageBox.Show(this, ex.Message, "BISO integration failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IntegrateButton.IsEnabled = true;
        }
    }
}
