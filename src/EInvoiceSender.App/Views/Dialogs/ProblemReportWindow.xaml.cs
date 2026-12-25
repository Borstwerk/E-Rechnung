using System.Runtime.InteropServices;
using System.Windows;
using EInvoiceSender.App.Services;
using EInvoiceSender.App.ViewModels;
using EInvoiceSender.Core.Diagnostics;
using EInvoiceSender.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EInvoiceSender.App.Views.Dialogs;

/// <summary>
/// Das Fenster „Problem melden“ (ER-041-REP-01). Den Text stellt
/// <see cref="ProblemReport"/> zusammen; hier wird er nur gezeigt, kopiert und
/// das Formular im Browser geöffnet.
/// </summary>
public partial class ProblemReportWindow : Window
{
    private readonly IShellService _shellService;

    public ProblemReportWindow(IShellService shellService)
    {
        _shellService = shellService ?? throw new ArgumentNullException(nameof(shellService));
        InitializeComponent();
    }

    /// <summary>Öffnet das Fenster mit dem aktuellen Stand der Anwendung.</summary>
    public static void Open(Window? owner, Exception? error = null)
    {
        ProblemReportWindow dialog = App.Services.GetRequiredService<ProblemReportWindow>();
        dialog.Meldetext.Text = ProblemReport.Create(
            App.Services.GetRequiredService<MainViewModel>().DescribeState() with { Error = error });

        // Ein Fenster, das noch nie zu sehen war, darf kein Besitzer sein.
        if (owner is { IsVisible: true })
        {
            dialog.Owner = owner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        dialog.ShowDialog();
    }

    private void OnCopyClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(Meldetext.Text);
            Rückmeldung.Text = "Der Text ist kopiert. Fügen Sie ihn im Formular unter „Angaben aus dem Programm“ ein.";
        }
        catch (Exception exception) when (exception is ExternalException or ArgumentNullException)
        {
            // Ein anderes Programm kann die Zwischenablage gerade sperren.
            Meldetext.Focus();
            Meldetext.SelectAll();
            Rückmeldung.Text = "Die Zwischenablage ist gerade belegt. Der Text ist markiert; kopieren Sie ihn mit Strg+C.";
        }
    }

    private async void OnOpenFormClicked(object sender, RoutedEventArgs e)
        => await _shellService
            .OpenUriAsync(ProjectLinks.BugReport(ProgramVersion.Text, Environment.OSVersion.Version))
            .ConfigureAwait(true);
}
