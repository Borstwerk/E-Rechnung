using System.Windows;
using System.Windows.Controls;
using EInvoiceSender.App.ViewModels;
using EInvoiceSender.App.Views.Dialogs;
using EInvoiceSender.Core.Batch;
using EInvoiceSender.Core.Text;
using Microsoft.Extensions.DependencyInjection;

namespace EInvoiceSender.App.Views;

/// <summary>
/// Das Hauptfenster.
///
/// Der Code hier beschränkt sich auf echte WPF-Aufgaben: Drag-and-drop,
/// Dateidialog, Unterfenster und das Ein- und Ausblenden des aktuellen
/// Schrittes. Alles Weitere steht im <see cref="MainViewModel"/>.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly UpdateReminderViewModel _updateReminder;

    public MainWindow(MainViewModel viewModel, UpdateReminderViewModel updateReminder)
    {
        _viewModel = viewModel;
        _updateReminder = updateReminder;

        InitializeComponent();
        WindowFit.ToWorkArea(this);

        DataContext = viewModel;
        Versionshinweis.DataContext = updateReminder;
        viewModel.ConfirmDiscardingBatch = ConfirmDiscardingBatch;
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.CurrentStep))
            {
                ShowCurrentStep();
            }
        };

        Loaded += OnLoadedAsync;
        ShowCurrentStep();
    }

    /// <summary>
    /// Beim Anzeigen die gespeicherte Firmenvorlage laden.
    ///
    /// <c>async void</c> ist hier unvermeidbar – WPF-Ereignisse haben keine
    /// andere Signatur. Deshalb fängt die Methode ihre Fehler selbst ab.
    /// </summary>
    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        try
        {
            await _viewModel.LoadTemplateAsync().ConfigureAwait(true);
            await _updateReminder.RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            _viewModel.ErrorMessage =
                "Die gespeicherten Vorgaben konnten nicht geladen werden. Sie können "
                + $"trotzdem weiterarbeiten. Technische Angabe: {exception.Message}";
        }
    }

    private void ShowCurrentStep()
    {
        UserControl[] views = [ViewSchritt1, ViewSchritt2, ViewSchritt3, ViewSchritt4, ViewSchritt5];

        for (int i = 0; i < views.Length; i++)
        {
            views[i].Visibility = (int)_viewModel.CurrentStep == i + 1
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = PdfDrop.MayContainPdf(DroppedFiles(e)) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>
    /// Hereingezogene PDFs annehmen. <c>async void</c> ist auch hier durch
    /// das WPF-Ereignis vorgegeben.
    /// </summary>
    private async void OnFileDropped(object sender, DragEventArgs e)
    {
        if (DroppedFiles(e) is not { } files || !PdfDrop.MayContainPdf(files))
        {
            return;
        }

        try
        {
            await _viewModel.TakeFilesAsync(files).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            _viewModel.ErrorMessage =
                $"Die Datei konnte nicht geprüft werden. Technische Angabe: {exception.Message}";
        }
    }

    private static string[]? DroppedFiles(DragEventArgs e) => e.Data.GetData(DataFormats.FileDrop) as string[];

    private bool ConfirmDiscardingBatch(int openPdfs)
        => MessageBox.Show(
            this,
            $"In der Liste {Plural.Word(openPdfs, "ist", "sind")} noch "
            + $"{Plural.Count(openPdfs, "Rechnung", "Rechnungen")} offen. „Neue Rechnung“ verwirft die "
            + "Liste und die Eingaben zur aktuellen Rechnung. Ihre PDFs und die bereits erzeugten "
            + "Dateien bleiben.\n\nTrotzdem neu beginnen?",
            "BorstWerk E-Rechnung",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No) == MessageBoxResult.Yes;

    /// <summary>Öffnet den Info-Bereich.</summary>
    private void OnAboutClicked(object sender, RoutedEventArgs e)
    {
        AboutWindow dialog = App.Services.GetRequiredService<AboutWindow>();
        dialog.Owner = this;
        dialog.ShowDialog();
    }

    private void OnReportProblemClicked(object sender, RoutedEventArgs e) => ProblemReportWindow.Open(this);

    /// <summary>
    /// Öffnet den getrennten read-only Prüfmodus. Das modale Fenster besitzt
    /// einen eigenen flüchtigen Zustand; der laufende Erzeugungsvorgang bleibt
    /// im <see cref="MainViewModel"/> unverändert erhalten.
    /// </summary>
    private void OnCheckEInvoiceClicked(object sender, RoutedEventArgs e)
    {
        EInvoiceCheckWindow dialog = App.Services.GetRequiredService<EInvoiceCheckWindow>();
        dialog.Owner = this;
        dialog.ShowDialog();
    }

    /// <summary>
    /// Öffnet die Einstellungen und übernimmt danach die geänderten Vorgaben.
    ///
    /// <c>async void</c> ist durch das WPF-Ereignis vorgegeben.
    /// </summary>
    private async void OnSettingsClicked(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(App.Services.GetRequiredService<SettingsViewModel>())
        {
            Owner = this,
        };

        dialog.ShowDialog();

        try
        {
            // Ob überhaupt etwas gespeichert wurde, entscheidet das ViewModel
            // anhand des Vorgangsstands – nicht dieses Fenster.
            await _viewModel.ApplyChangedTemplateAsync().ConfigureAwait(true);

            // Dort lässt sich auch der Hinweis auf neue Versionen abschalten.
            await _updateReminder.RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            _viewModel.ErrorMessage =
                "Die geänderten Vorgaben konnten nicht übernommen werden. Sie gelten ab dem "
                + $"nächsten Start. Technische Angabe: {exception.Message}";
        }
    }
}
