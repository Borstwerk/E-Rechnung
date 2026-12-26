using System.Text.RegularExpressions;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Eine erkannte Anzahlung. Netto und Steuer fehlen, wenn sie nicht feststehen.</summary>
internal sealed record DetectedPrepayment(decimal GrossAmount, string? InvoiceNumber, DateOnly? Date)
{
    public decimal? NetAmount { get; init; }
    public decimal? TaxAmount { get; init; }
    public decimal? VatRate { get; init; }

    /// <summary>Sind Netto und Steuer aus dem Bruttobetrag berechnet?</summary>
    public bool IsCalculated { get; init; }
}

/// <summary>Die Anzahlungen zwischen Gesamtbetrag und Zahlbetrag.</summary>
/// <param name="Items">Die einzelnen Anzahlungen.</param>
/// <param name="Payable">Der verbleibende Zahlbetrag.</param>
/// <param name="OtherLines">Das Dokument ohne diesen Bereich.</param>
internal sealed record DetectedPrepayments(
    IReadOnlyList<DetectedPrepayment> Items,
    DetectedValue<decimal> Payable,
    IReadOnlyList<PdfTextLine> OtherLines);

/// <summary>
/// Erkennt Anzahlungen, die vom Gesamtbetrag abgezogen werden (ER-050-DET-01).
///
/// Gelesen wird nur unterhalb des Gesamtbetrags, und nur, wenn die Zeilen als
/// Anzahlung benannt sind. Gesamtbetrag minus Anzahlungen muss auf den Cent
/// den Zahlbetrag ergeben. Ein einziger ungeklärter Betrag dazwischen verwirft
/// alles.
/// </summary>
internal static partial class PrepaymentDetector
{
    private const decimal TaxTolerance = 0.02m;

    private static readonly decimal[] VatRates = [19m, 7m, 0m];

    public static DetectedPrepayments? Detect(IReadOnlyList<PdfTextLine> lines, DetectedTotals totals)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(totals);

        if (totals.Gross is not { Confidence: DetectionConfidence.High } gross || gross.Value == 0m)
        {
            return null;
        }

        int first = lines.TakeWhile(line => line.Text != gross.SourceText).Count() + 1;
        var found = new List<DetectedPrepayment>();
        decimal open = Math.Abs(gross.Value);
        bool inList = false;

        for (int index = first; index < lines.Count; index++)
        {
            string text = lines[index].Text;
            decimal[] amounts = ReadAmounts(text);
            bool named = Keyword().IsMatch(text);

            if (amounts.Length == 0)
            {
                inList |= named;
                continue;
            }

            if (CashDiscount().IsMatch(text))
            {
                return null;
            }

            if (found.Count > 0 && Remainder().IsMatch(text))
            {
                return amounts is [var rest] && rest == open
                    ? new DetectedPrepayments(
                        [.. found.Select(item => WithSign(item, Math.Sign(gross.Value)))],
                        new DetectedValue<decimal>(
                            Math.Sign(gross.Value) * rest, DetectionConfidence.High, text,
                            "Gesamtbetrag abzüglich der Anzahlungen."),
                        [.. lines.Where((_, position) => position < first || position > index)])
                    : null;
            }

            if (found.Count > 0 && named && Sum().IsMatch(text)
                && amounts is [var sum] && sum == found.Sum(item => item.GrossAmount))
            {
                continue;
            }

            if (found.Count > 0 && !named && amounts is [var tax] && IncludedTax().IsMatch(text))
            {
                if (found[^1].TaxAmount is not null || tax >= found[^1].GrossAmount)
                {
                    return null;
                }

                found[^1] = WithTax(found[^1], tax);
                continue;
            }

            if ((!named && !inList) || !TryRead(text, amounts, out DetectedPrepayment item))
            {
                return null;
            }

            found.Add(item);
            open -= item.GrossAmount;
        }

        return null;
    }

    /// <summary>
    /// Ergänzt Netto und Steuer. Gerechnet wird nur mit dem einzigen Steuersatz
    /// der Rechnung; gibt es mehrere, bleibt beides offen.
    /// </summary>
    public static DetectedPrepayment Complete(DetectedPrepayment item, decimal? onlyVatRate)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (item is { NetAmount: { } net, TaxAmount: { } tax })
        {
            decimal[] rates =
            [
                .. VatRates.Where(rate =>
                    Math.Abs(Amounts.Round(net * rate / 100m) - tax) <= TaxTolerance),
            ];

            // Bei kleinen Beträgen passen mehrere Sätze. Dann gilt der der Rechnung.
            return onlyVatRate is { } own && rates.Contains(own) ? item with { VatRate = own }
                : rates is [var only] ? item with { VatRate = only }
                : item with { NetAmount = null, TaxAmount = null };
        }

        if (onlyVatRate is not { } vatRate)
        {
            return item;
        }

        decimal calculated = Amounts.NetOfGross(item.GrossAmount, vatRate);

        return item with
        {
            NetAmount = calculated,
            TaxAmount = item.GrossAmount - calculated,
            VatRate = vatRate,
            IsCalculated = true,
        };
    }

    private static bool TryRead(string text, decimal[] amounts, out DetectedPrepayment item)
    {
        string[] numbers = NamesOtherDocument().IsMatch(text) ? [] : Numbers(text);
        DateOnly[] dates = Dates(text);

        item = new DetectedPrepayment(
            amounts[^1],
            numbers is [var number] ? number : null,
            dates is [var date] ? date : null);

        switch (amounts)
        {
            case [> 0m]:
                return true;
            case [var net, var tax, var gross] when net > 0m && gross == net + tax:
                item = item with { NetAmount = net, TaxAmount = tax };
                return true;
            // „inkl. 76,00 EUR USt“ steht vor oder hinter dem Bruttobetrag.
            case [var one, var other] when TaxWord().IsMatch(text) && one != other:
                item = WithTax(item with { GrossAmount = Math.Max(one, other) }, Math.Min(one, other));
                return true;
            default:
                return false;
        }
    }

    private static DetectedPrepayment WithTax(DetectedPrepayment item, decimal tax)
        => item with { NetAmount = item.GrossAmount - tax, TaxAmount = tax };

    /// <summary>In einer stornierten Schlussrechnung tragen auch die Anzahlungen ein Minus.</summary>
    private static DetectedPrepayment WithSign(DetectedPrepayment item, int sign)
        => item with
        {
            GrossAmount = sign * item.GrossAmount,
            NetAmount = sign * item.NetAmount,
            TaxAmount = sign * item.TaxAmount,
        };

    /// <summary>Die Beträge ohne Vorzeichen: Der Abzug steht mal mit und mal ohne Minus da.</summary>
    private static decimal[] ReadAmounts(string text)
        =>
        [
            .. DetectionParsers.Amount().Matches(DetectionParsers.Percentage().Replace(text, " "))
                .Select(match => DetectionParsers.TryParseGermanDecimal(match.Value, out decimal value) ? value : 0m),
        ];

    private static DateOnly[] Dates(string text)
        =>
        [
            .. DetectionParsers.GermanDate().Matches(text)
                .Concat(DetectionParsers.IsoDate().Matches(text))
                .Select(match => DetectionParsers.TryParseFirstDate(match.Value, out DateOnly date)
                    ? date : (DateOnly?)null)
                .OfType<DateOnly>()
                .Distinct(),
        ];

    private static string[] Numbers(string text)
    {
        string rest = DetectionParsers.Amount().Replace(
            DetectionParsers.Percentage().Replace(
                DetectionParsers.IsoDate().Replace(DetectionParsers.GermanDate().Replace(text, " "), " "), " "), " ");

        return
        [
            .. InvoiceNumber().Matches(rest)
                .Select(match => match.Value.TrimEnd('.', '-', '/'))
                .Where(value => !Year().IsMatch(value))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    [GeneratedRegex(
        @"\b(?:anzahlung|abschlag|teilzahlung|teilrechnung|vorauszahlung|akonto)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Keyword();

    [GeneratedRegex(
        @"\b(?:rest(?:betrag|zahlung|forderung|summe)?\b|verbleib|offen(?:er|e)\b|zahlbetrag|zahlungsbetrag"
        + @"|zu\s+zahlen|noch\s+zu\b|schlusszahlung|endbetrag|endsumme|gesamtbetrag|rechnungsbetrag|zahllast)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Remainder();

    [GeneratedRegex(@"\b(?:summe|gesamt|insgesamt)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Sum();

    [GeneratedRegex(@"skonto", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CashDiscount();

    [GeneratedRegex(
        @"umsatzsteuer|mehrwertsteuer|\bmwst\b|\bust\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TaxWord();

    [GeneratedRegex(
        @"^\W*(?:darin|davon|enthalten|inkl|einschl).*(?:umsatzsteuer|mehrwertsteuer|\bmwst\b|\bust\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IncludedTax();

    [GeneratedRegex(
        @"auftrag|lieferschein|bestell|angebot|projekt|kunde|vertrag",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NamesOtherDocument();

    [GeneratedRegex(
        @"(?<![\w\-/.])(?=[\w\-/.]*\d)[A-Za-z0-9][\w\-/.]{2,29}(?![\w\-/])",
        RegexOptions.CultureInvariant)]
    private static partial Regex InvoiceNumber();

    [GeneratedRegex(@"^20\d\d$", RegexOptions.CultureInvariant)]
    private static partial Regex Year();
}
