using System.Globalization;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Schritt 3: Die sichtbare PDF neben den erfassten Daten zeigen und die
/// Übereinstimmung ausdrücklich bestätigen lassen.
///
/// Dieser Schritt trägt den fachlichen Kern der ganzen Anwendung: Die
/// strukturierten Daten sind vom Menschen eingegeben, nicht aus der PDF
/// gelesen. Ob beides zusammenpasst, kann nur der Mensch entscheiden – deshalb
/// die Pflichtbestätigung. Ohne sie sperrt der Kern die Erzeugung, nicht bloß
/// die Oberfläche.
/// </summary>
public sealed partial class ReviewViewModel : StepViewModel
{
    [ObservableProperty]
    private ImageSource? _previewImage;

    [ObservableProperty]
    private Invoice? _invoice;

    [ObservableProperty]
    private InvoiceTotals? _totals;

    /// <summary>
    /// Bestätigung, dass die erfassten Daten mit der sichtbaren PDF
    /// übereinstimmen.
    /// </summary>
    [ObservableProperty]
    private bool _contentMatchConfirmed;

    /// <summary>
    /// Bestätigung, eine bereits eingebettete Rechnung zu ersetzen. Wird nur
    /// abgefragt, wenn die gewählte PDF schon strukturierte Daten enthält.
    /// </summary>
    [ObservableProperty]
    private bool _existingInvoiceReplacementConfirmed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsReplacementQuestion))]
    private bool _sourceAlreadyContainsInvoice;

    /// <summary>Muss die Ersetzungsfrage überhaupt gestellt werden?</summary>
    public bool ShowsReplacementQuestion => SourceAlreadyContainsInvoice;

    /// <summary>
    /// Wohin die erzeugte Datei geschrieben wird.
    ///
    /// Steht bewusst in diesem Schritt und nicht nur in den Einstellungen: Der
    /// Anwender soll den Ordner unmittelbar vor dem Erzeugen sehen und ändern
    /// können. Die Vorgabe ist ein Unterordner der eigenen Dokumente – damit
    /// geht nie ein leerer Pfad in den Kern.
    /// </summary>
    [ObservableProperty]
    private string _outputDirectory = DefaultOutputDirectory;

    /// <summary>Die Vorgabe, solange nichts gespeichert ist.</summary>
    public static string DefaultOutputDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "EInvoiceSender");

    /// <summary>Das Format, für das die Angaben geprüft wurden.</summary>
    public EInvoiceFormat Format { get; private set; }

    /// <summary>Was gleich entsteht.</summary>
    public string FormatText => Format == EInvoiceFormat.XRechnung
        ? "XRechnung (XML-Datei ohne PDF)"
        : "ZUGFeRD-PDF";

    /// <summary>Leitweg-ID oder andere Referenz des Käufers.</summary>
    public string BuyerReferenceText => Invoice?.BuyerReference ?? string.Empty;

    /// <summary>In einer XRechnung ist die Referenz Pflicht und steht deshalb immer da.</summary>
    public bool ShowsBuyerReference => Format == EInvoiceFormat.XRechnung || BuyerReferenceText.Length > 0;

    /// <summary>
    /// Die Lieferanten- oder Kreditorennummer (BT-29). Sie gilt nur gegenüber
    /// diesem Käufer und kann gemerkt sein; deshalb wird sie hier noch einmal
    /// gezeigt.
    /// </summary>
    public string SupplierNumberText => Invoice?.Seller.SellerIdentifier ?? string.Empty;

    /// <summary>Steht eine Lieferantennummer auf der Rechnung?</summary>
    public bool HasSupplierNumber => SupplierNumberText.Length > 0;

    /// <summary>Die Art der Rechnung.</summary>
    public string KindText => Invoice?.Kind.ToDisplayText() ?? string.Empty;

    /// <summary>Der Verweis auf die ursprüngliche Rechnung, wie er in der E-Rechnung steht.</summary>
    public string ReferenceText => Invoice is null
        ? string.Empty
        : InvoiceWording.ReferenceText(Invoice) ?? string.Empty;

    /// <summary>Verweist der Beleg auf eine ursprüngliche Rechnung?</summary>
    public bool HasReference => ReferenceText.Length > 0;

    /// <summary>Wer zahlt an wen? Daran fällt eine vertauschte Richtung auf.</summary>
    public string PaymentDirectionText => Invoice is null || Totals is null
        ? string.Empty
        : InvoiceWording.PaymentDirection(Invoice, Totals);

    /// <summary>Verkäufer, einzeilig.</summary>
    public string SellerText => Invoice is null
        ? string.Empty
        : $"{Invoice.Seller.Name}, {Invoice.Seller.Address.PostalCode} {Invoice.Seller.Address.City}";

    /// <summary>Käufer, einzeilig.</summary>
    public string BuyerText => Invoice is null
        ? string.Empty
        : $"{Invoice.Buyer.Name}, {Invoice.Buyer.Address.PostalCode} {Invoice.Buyer.Address.City}";

    /// <summary>Wohin geliefert wurde, nur bei innergemeinschaftlicher Lieferung.</summary>
    public string DeliveryText
    {
        get
        {
            if (Invoice?.DeliveryAddress is not { } address)
            {
                return string.Empty;
            }

            string country = CountryCodeList.TryGetName(address.Country.Value, out string? name)
                ? name
                : address.Country.Value;

            return $"{address.PostalCode} {address.City}".Trim() is { Length: > 0 } place
                ? $"{place}, {country}"
                : country;
        }
    }

    /// <summary>Steht ein Lieferort in der E-Rechnung?</summary>
    public bool HasDelivery => DeliveryText.Length > 0;

    /// <summary>Käuferland als ISO-Code und verständlicher Ländername.</summary>
    public string BuyerCountryText
    {
        get
        {
            string code = Invoice?.Buyer.Address.Country.Value ?? string.Empty;

            return CountryCodeList.TryGetName(code, out string? name)
                ? $"{code} – {name}"
                : code;
        }
    }

    /// <summary>USt-IdNr. des Käufers.</summary>
    public string BuyerVatIdText => Invoice?.Buyer.VatId ?? string.Empty;

    /// <summary>E-Mail-Adresse des Käufers.</summary>
    public string BuyerEmailText => Invoice?.Buyer.Email ?? string.Empty;

    /// <summary>Rechnungsnummer.</summary>
    public string InvoiceNumberText => Invoice?.InvoiceNumber ?? string.Empty;

    /// <summary>Rechnungsdatum.</summary>
    public string IssueDateText => Invoice is null
        ? string.Empty
        : Invoice.IssueDate.ToString("d", CultureInfo.CurrentCulture);

    /// <summary>Fälligkeitsdatum.</summary>
    public string DueDateText => Invoice?.DueDate is { } dueDate
        ? dueDate.ToString("d", CultureInfo.CurrentCulture)
        : string.Empty;

    /// <summary>Nettobetrag.</summary>
    public string NetText => Money(Totals?.TaxBasisTotal);

    /// <summary>Steuerbetrag.</summary>
    public string TaxText => Money(Totals?.TaxTotal);

    /// <summary>Bruttobetrag.</summary>
    public string GrossText => Money(Totals?.GrandTotal);

    /// <summary>Zahlbetrag.</summary>
    public string PayableText => Money(Totals?.DuePayableAmount);

    /// <summary>Rabatt und Zuschläge auf die ganze Rechnung, je Angabe eine Zeile.</summary>
    public string AllowanceChargeText => string.Join(
        Environment.NewLine,
        (Invoice?.AllowancesAndCharges ?? [])
            .Select(a => $"{a.Reason}: {(a.IsCharge ? "+" : "−")} {Money(a.Amount)}"));

    /// <summary>Enthält die Rechnung Rabatt oder Zuschläge auf den Gesamtbetrag?</summary>
    public bool HasAllowanceCharge => AllowanceChargeText.Length > 0;

    /// <summary>Die abgesetzten Anzahlungen, wörtlich wie in der E-Rechnung.</summary>
    public string PrepaymentText => Invoice is null
        ? string.Empty
        : InvoiceWording.PrepaymentText(Invoice.Prepayments, Invoice.Currency.Value) ?? string.Empty;

    /// <summary>Setzt die Rechnung Anzahlungen ab?</summary>
    public bool HasPrepayments => PrepaymentText.Length > 0;

    /// <summary>Begründungen der Steuerbefreiung, je Kategorie eine Zeile.</summary>
    public string ExemptionReasonText => string.Join(
        Environment.NewLine,
        (Invoice?.ExemptionReasons ?? []).Select(r => $"{r.Category.ToDisplayText()}: {r.Reason}"));

    /// <summary>Enthält die Rechnung eine Begründung der Steuerbefreiung?</summary>
    public bool HasExemptionReason => ExemptionReasonText.Length > 0;

    /// <summary>Übernimmt den Stand aus den vorigen Schritten.</summary>
    public void Show(
        Invoice invoice,
        InvoiceTotals totals,
        ImageSource? preview,
        bool alreadyHybrid,
        EInvoiceFormat format)
    {
        Format = format;
        Invoice = invoice;
        Totals = totals;
        PreviewImage = preview;
        SourceAlreadyContainsInvoice = alreadyHybrid;

        OnPropertyChanged(nameof(FormatText));
        OnPropertyChanged(nameof(KindText));
        OnPropertyChanged(nameof(ReferenceText));
        OnPropertyChanged(nameof(HasReference));
        OnPropertyChanged(nameof(PaymentDirectionText));
        OnPropertyChanged(nameof(BuyerReferenceText));
        OnPropertyChanged(nameof(ShowsBuyerReference));
        OnPropertyChanged(nameof(DeliveryText));
        OnPropertyChanged(nameof(HasDelivery));
        OnPropertyChanged(nameof(SupplierNumberText));
        OnPropertyChanged(nameof(HasSupplierNumber));
        OnPropertyChanged(nameof(SellerText));
        OnPropertyChanged(nameof(BuyerText));
        OnPropertyChanged(nameof(BuyerCountryText));
        OnPropertyChanged(nameof(BuyerVatIdText));
        OnPropertyChanged(nameof(BuyerEmailText));
        OnPropertyChanged(nameof(InvoiceNumberText));
        OnPropertyChanged(nameof(IssueDateText));
        OnPropertyChanged(nameof(DueDateText));
        OnPropertyChanged(nameof(NetText));
        OnPropertyChanged(nameof(TaxText));
        OnPropertyChanged(nameof(GrossText));
        OnPropertyChanged(nameof(PayableText));
        OnPropertyChanged(nameof(AllowanceChargeText));
        OnPropertyChanged(nameof(HasAllowanceCharge));
        OnPropertyChanged(nameof(PrepaymentText));
        OnPropertyChanged(nameof(HasPrepayments));
        OnPropertyChanged(nameof(ExemptionReasonText));
        OnPropertyChanged(nameof(HasExemptionReason));
    }

    /// <summary>
    /// Zeigt die Warnungen aus Schritt 2 (ER-070-FIX-01). Sie halten nichts auf,
    /// gehören aber vor die Bestätigung und nicht erst neben die fertige Datei.
    /// </summary>
    public void ShowWarnings(IEnumerable<FindingViewModel> findings)
        => ShowFindings(new ValidationReport(
            findings.Select(item => item.Finding).Where(finding => finding.Severity == FindingSeverity.Warning)));

    /// <summary>Das Ergebnis des Abgleichs mit dem PDF-Betrag.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTotalsComparison))]
    [NotifyPropertyChangedFor(nameof(TotalsComparisonGlyph))]
    private TotalsComparison? _totalsComparison;

    /// <summary>Liegt ein Abgleich vor?</summary>
    public bool HasTotalsComparison => TotalsComparison is not null;

    /// <summary>Zeichen zur farbunabhängigen Kennzeichnung des Abgleichs.</summary>
    public string TotalsComparisonGlyph => TotalsComparison switch
    {
        { WasPerformed: true, Matches: true } => "\u2713",
        { WasPerformed: true } => "!",
        _ => "i",
    };

    /// <summary>Übernimmt das Ergebnis des Summenabgleichs.</summary>
    public void ShowTotalsComparison(TotalsComparison comparison) => TotalsComparison = comparison;

    /// <summary>Setzt den Schritt auf den Anfangszustand zurück.</summary>
    public void Reset()
    {
        ContentMatchConfirmed = false;
        ExistingInvoiceReplacementConfirmed = false;
        SourceAlreadyContainsInvoice = false;
        Invoice = null;
        Totals = null;
        TotalsComparison = null;
        PreviewImage = null;
        ClearFindings();
    }

    private string Money(decimal? value) => value is null
        ? string.Empty
        : string.Create(
            CultureInfo.CurrentCulture,
            $"{value.Value.ToString("N2", CultureInfo.CurrentCulture)} {Invoice?.Currency.Value}");
}
