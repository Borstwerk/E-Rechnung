using CommunityToolkit.Mvvm.ComponentModel;
using EInvoiceSender.Core.Calculation;

namespace EInvoiceSender.Core.Models;

/// <summary>
/// Eine bearbeitbare Anzahlung. Netto und Steuersatz gibt der Anwender ein,
/// Steuer und Brutto rechnet das Formular aus.
/// </summary>
public sealed partial class PrepaymentDraft : ObservableObject
{
    private bool _calculating;
    private bool _taxWasTyped;

    /// <summary>Nummer der Anzahlungs- oder Abschlagsrechnung, freiwillig.</summary>
    [ObservableProperty]
    private string _invoiceNumber = string.Empty;

    /// <summary>Datum dieser Rechnung, freiwillig.</summary>
    [ObservableProperty]
    private DateOnly? _date;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GrossAmount))]
    private string _netAmount = string.Empty;

    [ObservableProperty]
    private string _vatRate = string.Empty;

    /// <summary>
    /// Der Steuerbetrag. Er lässt sich überschreiben, weil die gestellte
    /// Rechnung um einen Cent anders gerundet sein kann.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GrossAmount))]
    private string _taxAmount = string.Empty;

    /// <summary>Brutto, nur zur Anzeige.</summary>
    public string GrossAmount
        => InvoiceDraft.TryParseDecimal(NetAmount, out decimal net)
           && InvoiceDraft.TryParseDecimal(TaxAmount, out decimal tax)
            ? (net + tax).ToString("0.00", InvoiceWording.German)
            : string.Empty;

    partial void OnNetAmountChanged(string value) => CalculateTax();

    partial void OnVatRateChanged(string value) => CalculateTax();

    partial void OnTaxAmountChanged(string value)
    {
        if (_calculating)
        {
            return;
        }

        // Ein geleertes Feld heißt: wieder selbst rechnen.
        _taxWasTyped = !string.IsNullOrWhiteSpace(value);
        CalculateTax();
    }

    private void CalculateTax()
    {
        if (_taxWasTyped)
        {
            return;
        }

        _calculating = true;
        TaxAmount = InvoiceDraft.TryParseDecimal(NetAmount, out decimal net)
                    && InvoiceDraft.TryParseDecimal(VatRate, out decimal rate)
            ? Amounts.Round(net * rate / 100m).ToString("0.00", InvoiceWording.German)
            : string.Empty;
        _calculating = false;
    }
}
