using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using EInvoiceSender.App.ViewModels;
using EInvoiceSender.App.Views.Dialogs;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.App.Views.Steps;

/// <summary>
/// Eingabemaske für die Rechnungsdaten. Die Fachlogik steht im zugehörigen
/// ViewModel; hier steht nur, was ohne WPF nicht geht.
/// </summary>
public partial class InvoiceDataView : UserControl
{
    public InvoiceDataView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is InvoiceDataViewModel previous)
        {
            previous.ShowFromTopRequested -= OnShowFromTopRequested;
        }

        if (e.NewValue is InvoiceDataViewModel current)
        {
            current.ShowFromTopRequested += OnShowFromTopRequested;
        }
    }

    private void OnShowFromTopRequested() => Seite.ScrollToTop();

    /// <summary>Springt vom Befund zu dem Eingabefeld, das er meint.</summary>
    private void OnGoToFieldClicked(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FindingViewModel { DraftProperty: { } property })
        {
            return;
        }

        // Die Felder dieser Liste entstehen aus einer Vorlage und stehen nicht
        // im logischen Baum. Angesprungen wird das erste.
        if (property == nameof(InvoiceDraft.ExemptionReasons))
        {
            Begründungen.BringIntoView();
            Begründungen.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
        else if (FindInput(Seite, $"Draft.{property}") is { } input)
        {
            input.BringIntoView();
            input.Focus();
        }
    }

    private void OnReportProblemClicked(object sender, RoutedEventArgs e)
        => ProblemReportWindow.Open(Window.GetWindow(this));

    /// <summary>
    /// Eine offene Zellenbearbeitung wird vorher abgeschlossen. Sonst zählte
    /// die Rückfrage im Fenster eine Position, die noch niemand bestätigt hat.
    /// </summary>
    private void OnAssignColumnsClicked(object sender, RoutedEventArgs e)
    {
        OnLineActionClicked(sender, e);
        TableAssignmentWindow.Open(Window.GetWindow(this));
    }

    private static FrameworkElement? FindInput(DependencyObject parent, string path)
    {
        foreach (DependencyObject child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            DependencyProperty? value = child switch
            {
                TextBox => TextBox.TextProperty,
                ComboBox => System.Windows.Controls.Primitives.Selector.SelectedValueProperty,
                DatePicker => DatePicker.SelectedDateProperty,
                _ => null,
            };

            if (value is not null
                && BindingOperations.GetBinding(child, value)?.Path.Path == path)
            {
                return (FrameworkElement)child;
            }

            if (FindInput(child, path) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// Schließt eine offene Zellenbearbeitung in allen Tabellen ab, bevor eine
    /// Schaltfläche darunter ihre Arbeit tut.
    ///
    /// **Der Fall aus dem manuellen Test:** Der Anwender tippt den Steuersatz
    /// der letzten Position, klickt sofort auf „Summen neu berechnen“ – und die
    /// Summen bleiben leer. Solange die Zelle im Bearbeitungsmodus ist, steht
    /// der getippte Wert nur im Bedienelement, nicht im Entwurf. Der Befehl
    /// rechnet dann mit dem Stand von vorher.
    ///
    /// <see cref="DataGrid.CommitEdit(DataGridEditingUnit, bool)"/> auf der
    /// Zeilenebene schreibt Zelle und Zeile zurück. WPF löst
    /// <see cref="System.Windows.Controls.Primitives.ButtonBase.Click"/> aus,
    /// **bevor** es den gebundenen Befehl ausführt – der Befehl sieht also
    /// bereits die fertigen Werte.
    ///
    /// Kein Umweg über ein Neuladen der Ansicht: Die Bearbeitung wird
    /// abgeschlossen, nicht die Anzeige neu aufgebaut.
    /// </summary>
    private void OnLineActionClicked(object sender, RoutedEventArgs e)
    {
        Positionen.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        RabattUndVersand.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
        Anzahlungen.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);
    }

    /// <summary>
    /// Der Knopf verschwindet, sobald das Land eingetragen ist. Ohne diesen
    /// Schritt verlöre die Tastatur dabei ihren Platz im Formular.
    /// </summary>
    private void OnGermanyClicked(object sender, RoutedEventArgs e) => Käuferland.Focus();
}
