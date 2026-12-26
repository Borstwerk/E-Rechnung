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
    private const int CopyAttempts = 4;
    private static readonly TimeSpan CopyPause = TimeSpan.FromMilliseconds(150);

    private readonly IShellService _shellService;

    public ProblemReportWindow(IShellService shellService)
    {
        _shellService = shellService ?? throw new ArgumentNullException(nameof(shellService));
        InitializeComponent();
        WindowFit.ToWorkArea(this);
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

    private async void OnCopyClicked(object sender, RoutedEventArgs e)
    {
        if (await TryCopyAsync(Meldetext.Text).ConfigureAwait(true))
        {
            Rückmeldung.Text = "Der Text ist kopiert. Fügen Sie ihn im Formular unter „Angaben aus dem Programm“ ein.";

            return;
        }

        Meldetext.Focus();
        Meldetext.SelectAll();
        Rückmeldung.Text = "Die Zwischenablage ist gerade belegt. Der Text ist markiert; kopieren Sie ihn mit Strg+C.";
    }

    /// <summary>
    /// Programme mit Zwischenablageverlauf lesen jede Änderung sofort und
    /// sperren die Zwischenablage dabei kurz. Dann hilft ein neuer Versuch.
    /// </summary>
    private static async Task<bool> TryCopyAsync(string text)
    {
        for (int attempt = 0; attempt < CopyAttempts; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(text, copy: true);

                return true;
            }
            catch (ExternalException)
            {
                await Task.Delay(CopyPause).ConfigureAwait(true);
            }
        }

        return false;
    }

    private async void OnOpenFormClicked(object sender, RoutedEventArgs e)
        => await _shellService
            .OpenUriAsync(ProjectLinks.BugReport(ProgramVersion.Text, Environment.OSVersion.Version))
            .ConfigureAwait(true);
}
