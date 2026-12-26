using System.Windows;
using EInvoiceSender.App.ViewModels;
using EInvoiceSender.Core.Text;

namespace EInvoiceSender.App.Views.Dialogs;

/// <summary>
/// Die Einstellungen. Gespeichert wird ausschließlich auf Knopfdruck – es gibt
/// bewusst kein stilles Übernehmen beim Schließen.
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        WindowFit.ToWorkArea(this);

        DataContext = viewModel;
        viewModel.ConfirmDeletingBuyers = ConfirmDeletingBuyers;
        Loaded += OnLoadedAsync;
    }

    /// <summary><c>async void</c> ist durch das WPF-Ereignis vorgegeben.</summary>
    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        try
        {
            await _viewModel.LoadAsync().ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            _viewModel.StatusMessage =
                $"Die Vorgaben konnten nicht geladen werden. Technische Angabe: {exception.Message}";
        }
    }

    private bool ConfirmDeletingBuyers(int count)
        => MessageBox.Show(
            this,
            $"{Plural.Count(count, "gemerkter Käufer wird", "gemerkte Käufer werden")} gelöscht. "
            + "Das lässt sich nicht rückgängig machen.\n\nTrotzdem löschen?",
            "BorstWerk E-Rechnung",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No) == MessageBoxResult.Yes;

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();
}
