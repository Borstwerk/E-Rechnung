using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EInvoiceSender.App.ViewModels;
using Microsoft.Win32;

namespace EInvoiceSender.App.Views.Dialogs;

/// <summary>Das getrennte Fenster für die read-only Bestandsaufnahme.</summary>
public partial class EInvoiceCheckWindow : Window
{
    private readonly EInvoiceCheckViewModel _viewModel;

    public EInvoiceCheckWindow(EInvoiceCheckViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        WindowFit.ToWorkArea(this);
        DataContext = viewModel;
    }

    /// <summary>
    /// Die Tabelle rollt für sich. Ist sie am Rand angekommen, soll das Mausrad
    /// die ganze Seite bewegen, statt über der Tabelle stehen zu bleiben.
    /// </summary>
    private void OnLinesMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not DataGrid grid || VisualTreeHelper.GetParent(grid) is not UIElement parent
            || FindScrollViewer(grid) is not { } viewer)
        {
            return;
        }

        // Bei langen Tabellen fehlt am Ende durch Rundung ein Bruchteil, daher der Spielraum.
        bool atEdge = e.Delta > 0
            ? viewer.VerticalOffset <= 0
            : viewer.VerticalOffset >= viewer.ScrollableHeight - 1;

        if (atEdge)
        {
            e.Handled = true;
            parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = MouseWheelEvent,
            });
        }
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject element)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(element, index);

            if ((child as ScrollViewer ?? FindScrollViewer(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = _viewModel.IsIdle && DroppedFile(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>Ob es wirklich eine E-Rechnung ist, entscheidet der Inhalt, nicht die Endung.</summary>
    private async void OnFileDropped(object sender, DragEventArgs e)
    {
        e.Handled = true;

        if (DroppedFile(e) is { } file)
        {
            await _viewModel.InspectCommand.ExecuteAsync(file).ConfigureAwait(true);
        }
    }

    /// <summary>Genau eine Datei. Bei mehreren wäre unklar, welche gemeint ist.</summary>
    private static string? DroppedFile(DragEventArgs e)
        => e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files ? files[0] : null;

    /// <summary>Wählt genau eine vorhandene PDF- oder XML-Datei zum Ansehen aus.</summary>
    private async void OnSelectClicked(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "E-Rechnung ansehen",
            Filter = "E-Rechnungen (*.pdf;*.xml)|*.pdf;*.xml",
            CheckFileExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        await _viewModel.InspectCommand.ExecuteAsync(dialog.FileName).ConfigureAwait(true);
    }

    /// <summary>Eine noch laufende Prüfung beim Schließen kontrolliert abbrechen.</summary>
    protected override void OnClosed(EventArgs e)
    {
        _viewModel.InspectCancelCommand.Execute(null);
        base.OnClosed(e);
    }
}
