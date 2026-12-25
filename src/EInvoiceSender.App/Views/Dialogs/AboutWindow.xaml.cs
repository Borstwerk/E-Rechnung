using System.Windows;
using EInvoiceSender.App.Services;
using EInvoiceSender.Core.Diagnostics;
using EInvoiceSender.Core.Services;

namespace EInvoiceSender.App.Views.Dialogs;

/// <summary>
/// Der Info-Bereich: Fassung, Verarbeitung, Lizenz, Entstehung und Grenzen.
///
/// Ohne ViewModel. Das Fenster zeigt eine einzige veränderliche Angabe – die
/// Fassungsnummer –, und die steht in der Assembly. Ein ViewModel mit
/// Abhängigkeitsauflösung dafür wäre eine Schicht ohne Aufgabe.
/// </summary>
public partial class AboutWindow : Window
{
    private readonly IShellService _shellService;
    private readonly DiagnosticLogDirectory _diagnosticLogDirectory;

    public AboutWindow(
        IShellService shellService,
        DiagnosticLogDirectory diagnosticLogDirectory)
    {
        _shellService = shellService ?? throw new ArgumentNullException(nameof(shellService));
        _diagnosticLogDirectory = diagnosticLogDirectory
            ?? throw new ArgumentNullException(nameof(diagnosticLogDirectory));

        InitializeComponent();

        Fassung.Text = $"Fassung {ProgramVersion.Text}";
        Downloadseite.Text = ProjectLinks.LatestRelease.AbsoluteUri;
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();

    private async void OnLookForNewVersionClicked(object sender, RoutedEventArgs e)
        => await _shellService.OpenUriAsync(ProjectLinks.LatestRelease).ConfigureAwait(true);

    private void OnReportProblemClicked(object sender, RoutedEventArgs e) => ProblemReportWindow.Open(this);

    private async void OnOpenDiagnosisFolderClicked(object sender, RoutedEventArgs e)
    {
        if (!_diagnosticLogDirectory.TryEnsureExists())
        {
            MessageBox.Show(
                this,
                "Der lokale Diagnoseordner konnte nicht geöffnet werden.",
                "BorstWerk E-Rechnung",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        await _shellService
            .OpenFolderAsync(_diagnosticLogDirectory.DirectoryPath)
            .ConfigureAwait(true);
    }
}
