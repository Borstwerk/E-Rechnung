using CommunityToolkit.Mvvm.ComponentModel;

namespace EInvoiceSender.Core.Models;

/// <summary>
/// Eine bearbeitbare Anzahlung. Netto und Steuersatz gibt der Anwender ein,
/// Steuer und Brutto rechnet das Formular aus.
/// </summary>
public sealed partial class PrepaymentDraft : ObservableObject
{
    private bool _calculating;
    private bool _taxWasTyped;
    private bool _settingAmounts;
    private bool _followsPrintedGross = true;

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

    /// <summary>
    /// Der Bruttobetrag aus der PDF, wenn dort Netto und Steuer fehlen. Mit dem
    /// Steuersatz lassen sich beide daraus berechnen.
    /// </summary>
    internal decimal? PrintedGross { get; init; }

    /// <summary>Brutto, nur zur Anzeige.</summary>
    public string GrossAmount
        => InvoiceDraft.TryParseDecimal(NetAmount, out decimal net)
           && InvoiceDraft.TryParseDecimal(TaxAmount, out decimal tax)
            ? (net + tax).ToString("0.00", InvoiceWording.German)
            : PrintedGross?.ToString("0.00", InvoiceWording.German) ?? string.Empty;

    partial void OnNetAmountChanged(string value)
    {
        // Ein geleertes Feld heißt: wieder aus dem Bruttobetrag rechnen.
        _followsPrintedGross = _settingAmounts || string.IsNullOrWhiteSpace(value);
        CalculateTax();
    }

    partial void OnVatRateChanged(string value)
    {
        if (PrintedGross is { } gross
            && _followsPrintedGross
            && InvoiceDraft.TryParseDecimal(value, out decimal rate)
            && rate >= 0m)
        {
            SetAmounts(Amounts.NetOfGross(gross, rate), gross);

            return;
        }

        CalculateTax();
    }

    /// <summary>
    /// Setzt Netto und Brutto. Weicht die Steuer durch Rundung von der
    /// gerechneten ab, gilt sie als eingetragen.
    /// </summary>
    internal void SetAmounts(decimal net, decimal gross)
    {
        string tax = (gross - net).ToString("0.00", InvoiceWording.German);

        _settingAmounts = true;
        _taxWasTyped = false;
        NetAmount = net.ToString("0.00", InvoiceWording.German);
        CalculateTax();

        if (TaxAmount != tax)
        {
            TaxAmount = tax;
        }

        _settingAmounts = false;
    }

    partial void OnTaxAmountChanged(string value)
    {
        if (_calculating)
        {
            return;
        }

        // Ein geleertes Feld heißt: wieder selbst rechnen.
        _taxWasTyped = !string.IsNullOrWhiteSpace(value);
        _followsPrintedGross &= _settingAmounts || !_taxWasTyped;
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

    /// <summary>So nennen Vorleseprogramme die Zeile.</summary>
    public override string ToString() => $"Anzahlung {InvoiceNumber}".TrimEnd();
}
