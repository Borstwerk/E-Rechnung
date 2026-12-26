using System.Windows;
using System.Windows.Controls;
using EInvoiceSender.App.ViewModels;
using Microsoft.Win32;

namespace EInvoiceSender.App.Views.Steps;

/// <summary>
/// Schritt 1. Der Code-behind öffnet nur den Windows-Dateidialog – eine
/// Aufgabe, die ohne WPF-Bezug nicht lösbar ist.
/// </summary>
public partial class PdfSelectionView : UserControl
{
    public PdfSelectionView() => InitializeComponent();

    /// <summary>
    /// <c>async void</c> ist durch das WPF-Ereignis vorgegeben; die Methode
    /// fängt ihre Fehler deshalb selbst ab.
    /// </summary>
    private async void OnSelectClicked(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this)?.DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "PDF-Rechnung auswählen",
            Filter = "PDF-Dateien (*.pdf)|*.pdf",
            CheckFileExists = true,
            Multiselect = true,
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        try
        {
            await viewModel.TakeFilesAsync(dialog.FileNames).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                "Die Datei konnte nicht geprüft werden.\n\nTechnische Angabe:\n" + exception.Message,
                "BorstWerk E-Rechnung", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
