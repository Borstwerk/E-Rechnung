using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using Microsoft.Extensions.Logging;

namespace EInvoiceSender.Core.Pdf;

/// <summary>Liest typische Rechnungsangaben aus dem Text einer PDF.</summary>
public interface IInvoiceDataDetector
{
    /// <summary>
    /// Wertet die PDF örtlich aus. <paramref name="ownCompany"/> ist die
    /// gespeicherte eigene Firmenvorlage; sie hilft dabei, Verkäufer und
    /// Käufer auseinanderzuhalten, und wird nur zum Vergleichen verwendet.
    /// </summary>
    Task<InvoiceDetectionResult> DetectAsync(
        string pdfPath,
        CompanyTemplate? ownCompany = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Erkennt Rechnungsangaben im bereits vorhandenen PDF-Text.
///
/// **Was diese Klasse ist:** eine Schreibhilfe. Sie füllt das Formular vor,
/// damit der Anwender nicht abtippen muss, was ohnehin schon dasteht.
///
/// **Was sie nicht ist:** eine Quelle der Wahrheit. Kein gelesener Wert geht
/// je unmittelbar in die E-Rechnung; der Weg führt immer über das Formular
/// und die Bestätigung durch den Menschen.
///
/// Diese Klasse koordiniert nur. Die Erkennungsregeln stehen in den vier
/// fachlich getrennten Detektoren unter <c>Detection</c>; die kleinen
/// Umwandlungen in <c>DetectionParsers</c>.
///
/// **Die Leitregel bei allen Zweifelsfällen lautet: lieber nichts vorschlagen
/// als etwas Falsches.** Ein leeres Feld kostet Tippen. Ein falsch gefülltes
/// Feld, das jemand übersieht, kostet eine fehlerhafte Rechnung.
/// </summary>
public sealed partial class InvoiceDataDetector(
    IPdfTextExtractor extractor,
    ILogger<InvoiceDataDetector> logger) : IInvoiceDataDetector
{
    private readonly IPdfTextExtractor _extractor = extractor;
    private readonly ILogger<InvoiceDataDetector> _logger = logger;

    /// <inheritdoc />
    public async Task<InvoiceDetectionResult> DetectAsync(
        string pdfPath,
        CompanyTemplate? ownCompany = null,
        CancellationToken cancellationToken = default)
    {
        PdfTextResult text = await _extractor.ExtractAsync(pdfPath, cancellationToken)
            .ConfigureAwait(false);

        if (!text.HasUsableText)
        {
            return InvoiceDetectionResult.WithoutText;
        }

        try
        {
            return Detect(text, ownCompany);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Die Erkennung ist eine Komfortfunktion und darf den Ablauf nie
            // aufhalten. Protokolliert wird nur die Fehlerart, nie Dateiinhalt.
            string reason = exception.GetType().Name;
            LogDetectionFailed(reason);

            return InvoiceDetectionResult.WithoutText with { HasUsableText = true };
        }
    }

    private static InvoiceDetectionResult Detect(PdfTextResult text, CompanyTemplate? ownCompany)
    {
        DetectedKindFacts kind = InvoiceKindDetector.Detect(text.Lines);
        bool signed = kind.Heading != KindHeading.None;
        DetectedDocument document = DocumentFieldDetector.Detect(text.Lines, kind);
        DetectedPayment payment = PaymentDetector.Detect(text.Lines);
        DetectedParties parties = PartyDetector.Detect(text.Lines, ownCompany, payment);
        DetectedTotals totals = TotalsDetector.Detect(text.Lines, signed);
        IReadOnlyList<PdfTextLine> lines = text.Lines;

        // Anzahlungen mindern nur den Zahlbetrag. Ohne sie bleibt eine
        // gewöhnliche Rechnung übrig, an der die Positionen gemessen werden.
        DetectedPrepayments? prepayments = PrepaymentDetector.Detect(lines, totals);

        if (prepayments is not null)
        {
            lines = prepayments.OtherLines;
            totals = TotalsDetector.Detect(lines, signed) with { Payable = null };
        }

        // Zuletzt und nur lesend: Der Positionsdetektor benutzt die bereits
        // unabhängig erkannten Summen als Gate. Er verändert sie nicht und
        // korrigiert auch keine Dokumentsumme aus Positionswerten – sonst
        // würde sich die Tabelle ihr eigenes Prüfmaß schreiben.
        PositionDetectionResult positions = PositionDetector.Detect(
            lines, totals, SmallBusinessNoteDetector.Applies(lines, totals), signed);

        InvoiceDetectionResult result = Combine(text, document, parties, payment, totals, positions);

        if (signed)
        {
            DetectedValue<InvoiceKind>? suggestion = InvoiceKindDetector.Suggest(kind, result.Totals);
            result = result with { Kind = suggestion, IsKindUnclear = suggestion is null };
        }

        return prepayments is null ? result : WithPrepayments(result, prepayments);
    }

    private static InvoiceDetectionResult WithPrepayments(
        InvoiceDetectionResult result, DetectedPrepayments prepayments)
    {
        decimal[] rates = result.Lines.Count > 0
            ? [.. result.Lines.Select(line => line.VatRate).Distinct()]
            : [.. result.Totals.VatRates.Where(rate => rate.IsUsable).Select(rate => rate.Value).Distinct()];
        decimal? onlyRate = rates is [var rate] ? rate : null;

        return result with
        {
            Totals = result.Totals with { Payable = prepayments.Payable },
            Prepayments = [.. prepayments.Items.Select(item => PrepaymentDetector.Complete(item, onlyRate))],
        };
    }

    private static InvoiceDetectionResult Combine(
        PdfTextResult text,
        DetectedDocument document,
        DetectedParties parties,
        DetectedPayment payment,
        DetectedTotals totals,
        PositionDetectionResult positions) => new()
        {
            HasUsableText = true,
            PageCount = text.PageCount,
            InvoiceNumber = document.InvoiceNumber,
            OrderReference = document.OrderReference,
            BuyerReference = document.BuyerReference,
            IssueDate = document.IssueDate,
            PrecedingInvoiceNumber = document.PrecedingInvoiceNumber,
            PrecedingInvoiceDate = document.PrecedingInvoiceDate,
            DeliveryDate = document.DeliveryDate,
            BillingPeriodStart = document.BillingPeriodStart,
            BillingPeriodEnd = document.BillingPeriodEnd,
            DueDate = document.DueDate,
            PaymentTerm = PaymentTermDetector.Detect(text.Lines),
            Currency = document.Currency,
            Seller = parties.Seller,
            Buyer = parties.Buyer,
            OwnCompanyProposal = parties.OwnCompanyProposal,
            Iban = payment.Iban,
            Bic = payment.Bic,
            Totals = positions.Totals ?? totals,
            Lines = positions.Lines,
            PositionRejection = positions.Rejection,
            AllowancesAndCharges = positions.AllowancesAndCharges,
        };

    [LoggerMessage(
        EventId = 4201,
        Level = LogLevel.Information,
        Message = "Die Rechnungserkennung ist fehlgeschlagen ({Reason}). Die Daten werden von Hand erfasst.")]
    private partial void LogDetectionFailed(string reason);
}
