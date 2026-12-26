using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using EInvoiceSender.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EInvoiceSender.App.Views.Dialogs;

/// <summary>
/// Das Fenster „Spalten zuordnen“ (ER-060-TAB-01). Alle Entscheidungen
/// stehen im ViewModel und im Kern; hier steht nur, was ohne WPF nicht geht.
/// </summary>
public partial class TableAssignmentWindow : Window
{
    private readonly TableAssignmentViewModel _viewModel;

    public TableAssignmentWindow(TableAssignmentViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

        InitializeComponent();
        WindowFit.ToWorkArea(this);
        DataContext = viewModel;

        viewModel.Taken += Close;
        viewModel.HeadingFocusRequested += OnHeadingFocusRequested;
        Loaded += OnLoaded;
    }

    /// <summary>Öffnet das Fenster zur Tabelle der aktuellen Rechnung.</summary>
    public static void Open(Window? owner)
    {
        TableAssignmentWindow dialog = App.Services.GetRequiredService<TableAssignmentWindow>();
        dialog.Owner = owner;
        dialog.ShowDialog();
    }

    /// <summary>Zeigt die vorgeschlagene Zeile, auch wenn sie weit unten steht.</summary>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedRow is { } row)
        {
            Textzeilen.ScrollIntoView(row);
        }

        Textzeilen.Focus();
    }

    /// <summary>
    /// Die neuen Zeilen entstehen erst nach dem Neuaufbau der Liste. Deshalb
    /// wartet der Fokus, bis sie da sind.
    /// </summary>
    private void OnHeadingFocusRequested(int index)
        => Dispatcher.BeginInvoke(
            () =>
            {
                if (Überschriften.ItemContainerGenerator.ContainerFromIndex(index) is FrameworkElement row)
                {
                    row.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                }
            },
            DispatcherPriority.Loaded);
}
