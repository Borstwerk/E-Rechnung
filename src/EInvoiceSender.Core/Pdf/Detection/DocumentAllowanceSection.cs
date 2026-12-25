using System.Text.RegularExpressions;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Ein erkannter Rabatt oder Zuschlag auf die ganze Rechnung. Der Betrag ist
/// immer positiv, der Grund ist der Text der PDF.
/// </summary>
internal sealed record DetectedAllowanceCharge(
    bool IsCharge, decimal Amount, string Reason, VatCategory VatCategory, decimal VatRate);

/// <summary>
/// Der Bereich zwischen den Positionen und der Nettosumme, wenn dort Rabatt
/// oder Versandkosten stehen (ER-035-DET-01).
///
/// Gelesen wird nur, was eindeutig benannt ist. Ob es stimmt, entscheidet die
/// Rechnung: Jede Zeile mit einem Betrag muss sich aus den Positionen und den
/// Zeilen davor ergeben. Ein einziger ungeklärter Betrag verwirft alles.
/// </summary>
internal sealed partial class DocumentAllowanceSection
{
    private readonly PdfTextLine[] _lines;

    private DocumentAllowanceSection(PdfTextLine[] lines, DetectedTotals totals)
    {
        _lines = lines;
        Totals = totals;
    }

    /// <summary>
    /// Die Summen unterhalb der letzten Rabatt- oder Zuschlagzeile. Eine
    /// Zwischensumme davor ist nicht die Nettosumme.
    /// </summary>
    public DetectedTotals Totals { get; }

    /// <summary>
    /// Sucht den Bereich unter dem Tabellenkopf. Er endet vor der Steuer und
    /// dem Gesamtbetrag: Was danach abgezogen wird, mindert den Zahlbetrag und
    /// nicht den Nettobetrag.
    /// </summary>
    public static DocumentAllowanceSection? Find(
        IReadOnlyList<PdfTextLine> lines, PdfTextLine header, DetectedTotals totals)
    {
        PdfTextLine[] below =
        [
            .. lines
                .Where(line => line.PageNumber > header.PageNumber
                               || (line.PageNumber == header.PageNumber && line.Top > header.Top))
                .OrderBy(line => line.PageNumber)
                .ThenBy(line => line.Top),
        ];

        int end = Array.FindIndex(below, line => TotalsDetector.IsTaxOrGrossLine(line.Text));
        int last = Array.FindLastIndex(
            below, (end < 0 ? below.Length : end) - 1,
            line => TryRead(line.Text, out Row row) && row.Amount > 0m);

        return last < 0
            ? null
            : new DocumentAllowanceSection(
                below[..(last + 1)],
                TotalsDetector.Detect(below[(last + 1)..]) with { VatRates = totals.VatRates });
    }

    /// <summary>
    /// Beginnt mit dieser Zeile der Bereich? Entweder steht dort schon ein
    /// Rabatt oder Zuschlag oder die Summe der Positionen, egal wie sie heißt.
    /// </summary>
    public bool StartsWith(PdfTextLine line, decimal positionTotal)
        => _lines.Contains(line)
           && (TryRead(line.Text, out _) || IsAmount(line.Text, positionTotal));

    /// <summary>
    /// Rechnet den Bereich ab der ersten Zeile hinter den Positionen nach.
    /// Liefert <see langword="null"/>, sobald etwas nicht aufgeht.
    /// </summary>
    /// <param name="first">Die Zeile, mit der die Positionen enden.</param>
    /// <param name="skipFirst">Ist sie eine schon geprüfte Zwischensumme?</param>
    public IReadOnlyList<DetectedAllowanceCharge>? Reconcile(
        PdfTextLine first, bool skipFirst, IReadOnlyList<DetectedInvoiceLine> positions, decimal positionTotal)
    {
        int start = Array.IndexOf(_lines, first);

        // Auf mehrere Steuersätze lässt sich ein Rabatt nicht sicher verteilen.
        (VatCategory Category, decimal Rate)[] taxes =
            [.. positions.Select(line => (line.VatCategory, line.VatRate)).Distinct()];

        if (start < 0 || taxes is not [var tax])
        {
            return null;
        }

        var found = new List<DetectedAllowanceCharge>();
        decimal running = positionTotal;

        foreach (PdfTextLine line in _lines[(skipFirst ? start + 1 : start)..])
        {
            if (TryRead(line.Text, out Row row))
            {
                if (!IsPlausible(row, positionTotal, running, tax.Rate))
                {
                    return null;
                }

                if (row.Amount > 0m)
                {
                    running += row.IsCharge ? row.Amount : -row.Amount;
                    found.Add(new DetectedAllowanceCharge(
                        row.IsCharge, row.Amount, row.Reason, tax.Category, tax.Rate));
                }
            }
            else if (PositionTablePages.HasAmount(line) && !IsAmount(line.Text, running))
            {
                return null;
            }
        }

        return found;
    }

    /// <summary>
    /// Ein genannter Prozentsatz muss den Betrag ergeben, bezogen auf die
    /// Positionen oder den bis dahin verminderten Betrag. Neben einem Zuschlag
    /// steht dagegen höchstens der Steuersatz.
    /// </summary>
    private static bool IsPlausible(Row row, decimal positionTotal, decimal running, decimal vatRate)
    {
        if (row.Base is { } stated && stated != positionTotal && stated != running)
        {
            return false;
        }

        if (row.Percent is not { } percent)
        {
            return true;
        }

        return row.IsCharge
            ? percent == vatRate
            : new[] { positionTotal, running }.Any(
                basis => Amounts.Round(basis * percent / 100m) == row.Amount);
    }

    private static bool IsAmount(string text, decimal expected)
        => DetectionParsers.Amount().Count(text) == 1
           && DetectionParsers.TryParseLastAmount(text, out decimal amount)
           && amount == expected;

    private static bool TryRead(string text, out Row row)
    {
        row = default;

        Match match = Line().Match(text.Trim());

        if (!match.Success
            || !DetectionParsers.TryParseGermanDecimal(match.Groups["betrag"].Value, out decimal amount))
        {
            return false;
        }

        string reason = match.Groups["text"].Value.Trim().TrimEnd(':').TrimEnd();
        bool isCharge = Charge().IsMatch(reason);

        // Vorzeichen und Wortlaut müssen dasselbe sagen: Ein Rabatt mit
        // „zzgl.“ oder Versandkosten mit Minus sind nicht eindeutig.
        bool contradicts = isCharge
            ? match.Groups["ab"].Success || match.Groups["minus"].Success
            : match.Groups["zu"].Success;

        if (isCharge == Discount().IsMatch(reason) || contradicts || Unclear().IsMatch(reason))
        {
            return false;
        }

        MatchCollection percentages = DetectionParsers.Percentage().Matches(reason);
        MatchCollection amounts = DetectionParsers.Amount().Matches(
            DetectionParsers.Percentage().Replace(reason, " "));
        Match basis = Basis().Match(reason);

        if (percentages.Count > 1 || amounts.Count != (basis.Success ? 1 : 0))
        {
            return false;
        }

        row = new Row(
            isCharge, amount, reason,
            percentages.Count == 0 ? null : Number(percentages[0].Groups["satz"].Value),
            basis.Success ? Number(basis.Groups["betrag"].Value) : null);

        return true;
    }

    private static decimal? Number(string text)
        => DetectionParsers.TryParseGermanDecimal(text, out decimal value) ? value : null;

    private readonly record struct Row(
        bool IsCharge, decimal Amount, string Reason, decimal? Percent, decimal? Base);

    [GeneratedRegex(
        @"^(?:(?<ab>abzgl\.?|abzüglich|\./\.|minus\b|[-−–])|(?<zu>zzgl\.?|zuzüglich|plus\b|\+))?\s*"
        + @"(?<text>(?:\p{L}|\d{1,2}(?:,\d{1,2})?\s*%).*?)\s*"
        + @"(?<minus>[-−–]\s*)?(?:(?<!\d\s*)(?:€|EUR)\s*)?"
        + @"(?<![\d.,])(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2})(?<minus>-)?(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Line();

    [GeneratedRegex(
        @"\b\w*(?:rabatt|preisnachlass)\b|\bnachlass\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Discount();

    [GeneratedRegex(
        @"\b(?:versand|porto|fracht|verpackungs?)(?:kosten)?(?:pauschale)?\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Charge();

    /// <summary>
    /// Bedingungen, Bruttoangaben und bloße Hinweise. „zahl“ deckt Zahlung,
    /// Anzahlung und bezahlt ab.
    /// </summary>
    [GeneratedRegex(
        @"skonto|zahl|inkl|einschl|enthalten|brutto|spar|frei|statt|gutsch|bereits|mwst|steuer|\bust\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Unclear();

    [GeneratedRegex(
        @"\b(?:auf|von|aus)\s+(?:(?:€|EUR)\s*)?(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2})(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Basis();
}
