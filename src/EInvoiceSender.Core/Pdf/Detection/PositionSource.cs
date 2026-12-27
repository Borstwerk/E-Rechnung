using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Alles, woran Positionen gemessen werden, außer der Tabelle selbst.
///
/// Bleibt im Arbeitsspeicher, wenn kein bekannter Tabellenkopf gefunden wurde.
/// Eine spätere Zuordnung rechnet so gegen genau dieselben Zeilen und Summen.
/// </summary>
/// <param name="Lines">Alle Textzeilen ohne die Zeilen zu Anzahlungen.</param>
/// <param name="Totals">Die unabhängig von den Positionen gelesenen Summen.</param>
/// <param name="Exemption">Die Steuerkategorie, deren Grund das Dokument ausdrücklich nennt.</param>
/// <param name="Kind">Was die Überschrift über die Art der Rechnung sagt.</param>
/// <param name="Prepayments">Die abgesetzten Anzahlungen, falls es welche gibt.</param>
internal sealed record PositionSource(
    IReadOnlyList<PdfTextLine> Lines,
    DetectedTotals Totals,
    VatCategory? Exemption,
    DetectedKindFacts Kind,
    DetectedPrepayments? Prepayments)
{
    /// <summary>Dürfen Mengen und Beträge ein Minus tragen?</summary>
    public bool IsSigned => Kind.Heading != KindHeading.None;

    /// <summary>
    /// Trägt die Positionen in ein Ergebnis ein, samt allem, was von ihnen
    /// abhängt: Summen, Rechnungsart und Anzahlungen.
    /// </summary>
    public InvoiceDetectionResult Complete(InvoiceDetectionResult result, PositionDetectionResult positions)
    {
        result = result with
        {
            Totals = positions.Totals ?? Totals,
            Lines = positions.Lines,
            PositionRejection = positions.Rejection,
            AllowancesAndCharges = positions.AllowancesAndCharges,
        };

        if (IsSigned)
        {
            DetectedValue<InvoiceKind>? suggestion = InvoiceKindDetector.Suggest(Kind, result.Totals);
            result = result with { Kind = suggestion, IsKindUnclear = suggestion is null };
        }

        return Prepayments is null ? result : WithPrepayments(result, Prepayments);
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
}
