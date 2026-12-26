using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EInvoiceSender.App.Presentation;
using EInvoiceSender.Core.Checking;
using EInvoiceSender.Core.Viewing;
using Microsoft.Extensions.Logging;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Flüchtiger Oberflächenzustand für die technische Bestandsaufnahme einer
/// fertigen E-Rechnung. Er gehört ausdrücklich nicht zum Erzeugungswizard.
/// </summary>
public sealed partial class EInvoiceCheckViewModel(
    IEInvoiceCheckService service,
    ILogger<EInvoiceCheckViewModel> logger) : StepViewModel
{
    private readonly IEInvoiceCheckService _service =
        service ?? throw new ArgumentNullException(nameof(service));
    private readonly ILogger<EInvoiceCheckViewModel> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Läuft gerade eine Bestandsaufnahme?</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool _isChecking;

    /// <summary>Kann eine andere Datei gewählt werden?</summary>
    public bool IsIdle => !IsChecking;

    /// <summary>Nur der Dateiname, nie der vollständige Pfad.</summary>
    [ObservableProperty]
    private string _selectedFileName = string.Empty;

    /// <summary>Das unverändert dargestellte Ergebnis des Core-Dienstes.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResult))]
    [NotifyPropertyChangedFor(nameof(HasDocumentInfo))]
    [NotifyPropertyChangedFor(nameof(Page))]
    [NotifyPropertyChangedFor(nameof(HasPage))]
    [NotifyPropertyChangedFor(nameof(HasNoPage))]
    [NotifyPropertyChangedFor(nameof(HasNotShown))]
    [NotifyPropertyChangedFor(nameof(HasMissingLines))]
    [NotifyPropertyChangedFor(nameof(IsPdf))]
    [NotifyPropertyChangedFor(nameof(HasInvoiceSummary))]
    [NotifyPropertyChangedFor(nameof(IssueDateText))]
    [NotifyPropertyChangedFor(nameof(LineTotalText))]
    [NotifyPropertyChangedFor(nameof(TaxBasisTotalText))]
    [NotifyPropertyChangedFor(nameof(TaxTotalText))]
    [NotifyPropertyChangedFor(nameof(GrandTotalText))]
    [NotifyPropertyChangedFor(nameof(DuePayableAmountText))]
    [NotifyPropertyChangedFor(nameof(TypeCodeText))]
    [NotifyPropertyChangedFor(nameof(PaidAmountText))]
    [NotifyPropertyChangedFor(nameof(PrecedingInvoiceText))]
    private CheckEInvoiceResult? _result;

    /// <summary>Liegt ein Ergebnis vor, auch wenn es vorzeitig endete?</summary>
    public bool HasResult => Result is not null;

    /// <summary>Die Rechnung zum Ansehen, falls die Datei eine auswertbare enthält.</summary>
    public InvoicePage? Page => Result?.Page;

    /// <summary>Gibt es eine Rechnung zum Ansehen?</summary>
    public bool HasPage => Page is not null;

    /// <summary>Wurde eine Datei gelesen, aber keine Rechnung darin gefunden?</summary>
    public bool HasNoPage => HasResult && !HasPage;

    /// <summary>Steht in der Datei etwas, das die Rechnungsseite nicht zeigt?</summary>
    public bool HasNotShown => Page?.NotShown.Count > 0;

    /// <summary>Fehlen Positionen, gehört eine Erklärung an ihre Stelle.</summary>
    public bool HasMissingLines => Page is { HasLines: false };

    /// <summary>Bei einer PDF kann die sichtbare Seite von den Rechnungsdaten abweichen.</summary>
    public bool IsPdf => HasPage && HasDocumentInfo;

    /// <summary>
    /// Welche Seite vorn liegt: 0 ist die Rechnung, 1 sind die technischen
    /// Angaben. Ohne lesbare Rechnung stehen dort die Gründe.
    /// </summary>
    [ObservableProperty]
    private int _selectedPage;

    /// <summary>Konnten technische PDF-Angaben gelesen werden?</summary>
    public bool HasDocumentInfo => Result?.DocumentInfo is not null;

    /// <summary>Konnte eine CII-Rechnungsübersicht gelesen werden?</summary>
    public bool HasInvoiceSummary => Result?.InvoiceSummary is not null;

    /// <summary>BT-2 als deutsches Datum ohne Uhrzeit.</summary>
    public string IssueDateText =>
        EInvoiceCheckDisplayFormatter.FormatDate(Result?.InvoiceSummary?.IssueDate);

    /// <summary>BT-106 mit der gelesenen Rechnungswährung.</summary>
    public string LineTotalText => FormatMoney(Result?.InvoiceSummary?.LineTotal);

    /// <summary>BT-109 mit der gelesenen Rechnungswährung.</summary>
    public string TaxBasisTotalText => FormatMoney(Result?.InvoiceSummary?.TaxBasisTotal);

    /// <summary>BT-110 mit der gelesenen Rechnungswährung.</summary>
    public string TaxTotalText => FormatMoney(Result?.InvoiceSummary?.TaxTotal);

    /// <summary>BT-112 mit der gelesenen Rechnungswährung.</summary>
    public string GrandTotalText => FormatMoney(Result?.InvoiceSummary?.GrandTotal);

    /// <summary>BT-115 mit der gelesenen Rechnungswährung.</summary>
    public string DuePayableAmountText => FormatMoney(Result?.InvoiceSummary?.DuePayableAmount);

    /// <summary>Rechnungsart (BT-3) als Code und Klartext.</summary>
    public string TypeCodeText => EInvoiceCheckDisplayFormatter.FormatTypeCode(Result?.InvoiceSummary?.TypeCode);

    /// <summary>Bereits gezahlter Betrag (BT-113).</summary>
    public string PaidAmountText => FormatMoney(Result?.InvoiceSummary?.PaidAmount);

    /// <summary>Ursprüngliche Rechnung (BG-3).</summary>
    public string PrecedingInvoiceText => EInvoiceCheckDisplayFormatter.FormatPrecedingInvoice(
        Result?.InvoiceSummary?.PrecedingInvoiceNumbers, Result?.InvoiceSummary?.PrecedingInvoiceDate);

    /// <summary>Zusammenfassung ohne Aussage über Normkonformität.</summary>
    [ObservableProperty]
    private string _summaryText =
        "Wählen Sie eine fertige ZUGFeRD-PDF oder XRechnung (XML) aus, oder ziehen Sie sie in dieses Fenster.";

    /// <summary>
    /// Prüft eine Datei. Jede Auswahl beginnt mit einem leeren Anzeigestand,
    /// damit kein Wert der vorigen Rechnung neben neuen Befunden stehenbleibt.
    /// </summary>
    [RelayCommand(IncludeCancelCommand = true)]
    public async Task InspectAsync(string? path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path) || IsChecking)
        {
            return;
        }

        BeginInspection(path);

        try
        {
            CheckEInvoiceResult ergebnis = await _service
                .CheckAsync(new CheckEInvoiceRequest(path), cancellationToken)
                .ConfigureAwait(true);

            Result = ergebnis;
            SelectedPage = ergebnis.Canceled || HasPage ? 0 : 1;
            ShowFindings(ergebnis.Report);
            SummaryText = Describe(ergebnis);
        }
        catch (Exception exception)
        {
            // Der Core bildet unbrauchbare Eingaben als Befunde ab. Dieser
            // Schutz bleibt für echte Laufzeitstörungen wie einen während des
            // Lesens entfernten Datenträger. Das sichere Diagnoselog schreibt
            // ausschließlich Exceptiontypen und Methodennamen.
            LogInspectionFailed(_logger, exception);
            Result = null;
            ClearFindings();
            SummaryText = "Die Datei konnte wegen einer technischen Störung nicht gelesen werden. "
                          + "Sie wurde nicht verändert.";
        }
        finally
        {
            IsChecking = false;
        }
    }

    private void BeginInspection(string path)
    {
        Result = null;
        ClearFindings();
        SelectedFileName = Path.GetFileName(path);
        SummaryText = "Die Datei wird gelesen …";
        IsChecking = true;
    }

    private static string Describe(CheckEInvoiceResult ergebnis)
    {
        if (ergebnis.Canceled)
        {
            return "Das Lesen wurde abgebrochen. Die Datei wurde nicht verändert.";
        }

        return ergebnis.Completed
            ? "Die Datei wurde gelesen. Ob die Rechnung den Regeln entspricht und stimmt, "
              + "wurde dabei nicht geprüft."
            : "Die Datei ließ sich nicht vollständig lesen. "
              + "Die Befunde nennen den Grund; die Datei wurde nicht verändert.";
    }

    private string FormatMoney(decimal? amount)
        => EInvoiceCheckDisplayFormatter.FormatMoney(amount, Result?.InvoiceSummary?.Currency);

    [LoggerMessage(
        EventId = 2200,
        Level = LogLevel.Error,
        Message = "Technische Bestandsaufnahme einer E-Rechnung unerwartet abgebrochen.")]
    private static partial void LogInspectionFailed(ILogger logger, Exception exception);
}
