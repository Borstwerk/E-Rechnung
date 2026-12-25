using System.Globalization;
using System.Text.RegularExpressions;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Ein Zahlungsziel, das die Rechnung in Tagen nennt.</summary>
/// <param name="NetDays">Tage bis zur Zahlung ohne Abzug, nie die Skontofrist.</param>
/// <param name="Text">Der Wortlaut in der Rechnung.</param>
public sealed record DetectedPaymentTerm(int NetDays, string Text);

/// <summary>
/// Liest das Zahlungsziel aus Angaben wie „Zahlbar innerhalb von 14 Tagen“
/// oder „14Tg/3%/30“.
///
/// Ein falsches Fälligkeitsdatum fällt weniger auf als ein leeres. Deshalb
/// zählen nur Formulierungen, die Frist und Zahlung ausdrücklich verbinden.
/// Eine Frist „nach Erhalt“ beginnt an einem Tag, den die Rechnung nicht nennt.
/// </summary>
internal static partial class PaymentTermDetector
{
    private const double MaximumLineDistanceInPoints = 20d;
    private const int MaximumDays = 365;

    public static DetectedValue<DetectedPaymentTerm>? Detect(IReadOnlyList<PdfTextLine> lines)
    {
        Reading[] readings = [.. lines.Select((_, index) => Read(lines, index)).OfType<Reading>()];
        Reading[] net = [.. readings.Where(reading => !reading.IsDiscount)];

        // Dieselbe Frist darf mehrfach dastehen, zwei verschiedene nicht.
        if (net.Select(reading => reading.Days).Distinct().Count() != 1)
        {
            return null;
        }

        string text = string.Join(' ', readings
            .Where(reading => reading.IsDiscount || reading == net[0])
            .Select(reading => reading.Text)
            .Distinct());

        return new DetectedValue<DetectedPaymentTerm>(
            new DetectedPaymentTerm(net[0].Days, text), DetectionConfidence.Medium, text,
            "Tage ohne Abzug, gerechnet ab Rechnungsdatum.");
    }

    /// <summary>
    /// Nennt der Text eine Frist in Tagen? Dann ist ein Datum in der Zeile
    /// darunter nicht sein Wert.
    /// </summary>
    public static bool NamesDays(string text) => Days().IsMatch(text);

    private static Reading? Read(IReadOnlyList<PdfTextLine> lines, int index)
    {
        PdfTextLine line = lines[index];
        IReadOnlyList<PdfTextSegment> segments = line.Segments;

        // Neben der Frist kann in derselben Zeile etwas ganz anderes stehen.
        // Deshalb zuerst jeder Abschnitt für sich, dann Beschriftung und Wert.
        IEnumerable<string> candidates =
        [
            .. segments.Select(segment => segment.Text),
            .. segments.Zip(segments.Skip(1)).Select(pair => $"{pair.First.Text} {pair.Second.Text}"),
        ];

        // Ein Satz, der mitten in der Frist umbricht.
        if (index + 1 < lines.Count
            && lines[index + 1].PageNumber == line.PageNumber
            && lines[index + 1].Top - line.Top <= MaximumLineDistanceInPoints
            && BreaksInsideTerm().IsMatch(line.Text))
        {
            candidates = candidates.Append($"{line.Text} {lines[index + 1].Text}");
        }

        return candidates.Select(candidate => Read(candidate.Trim())).FirstOrDefault(reading => reading is not null);
    }

    private static Reading? Read(string text)
    {
        if (OtherDeadline().IsMatch(text))
        {
            return null;
        }

        Match shortForm = ShortForm().Match(text);

        if (shortForm.Success)
        {
            int discountDays = Number(shortForm, "skonto");
            int netDays = Number(shortForm, "tage");

            return netDays > discountDays ? Net(netDays, text) : null;
        }

        int percentages = text.Count(character => character == '%');

        return percentages > 0
            ? ReadWithDiscount(text, percentages)
            : Sentences().Split(text)
                .Select(sentence => NetTerm().Match(sentence) is { Success: true } match
                                    && (match.Groups["ziel"].Success || Payment().IsMatch(sentence))
                    ? Net(Number(match, "tage"), text)
                    : null)
                .FirstOrDefault(reading => reading is not null);
    }

    /// <summary>
    /// Mit Skonto stehen mehrere Fristen im Text. Zu jedem Prozentsatz gehört
    /// eine, und genau eine längere muss ausdrücklich ohne Abzug gelten.
    /// </summary>
    private static Reading? ReadWithDiscount(string text, int percentages)
    {
        if (!text.Contains("skonto", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        int[] days = [.. Days().Matches(text).Select(match => Number(match, "tage"))];

        if (days.Length == percentages)
        {
            return new Reading(0, text, IsDiscount: true);
        }

        MatchCollection net = WithoutDeduction().Matches(text);

        return days.Length == percentages + 1
               && days.Distinct().Count() == days.Length
               && net.Count == 1
               && Number(net[0], "tage") == days.Max()
            ? Net(days.Max(), text)
            : null;
    }

    private static Reading? Net(int days, string text)
        => days is > 0 and <= MaximumDays ? new Reading(days, text, IsDiscount: false) : null;

    private static int Number(Match match, string group)
        => int.Parse(match.Groups[group].Value, NumberStyles.None, CultureInfo.InvariantCulture);

    private sealed record Reading(int Days, string Text, bool IsDiscount);

    [GeneratedRegex(@"(?<![\d.,])(?<tage>\d{1,3})\s*(?:tagen|tage|tg)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Days();

    /// <summary>Fristen, die nichts mit der Zahlung zu tun haben oder deren Beginn offen ist.</summary>
    [GeneratedRegex(
        @"erhalt|(?<!zahlungs)eingang|zugang|sofort|verzug|widerruf|gewährleist|garantie|lieferung|lieferzeit|"
        + @"lieferfrist|versand|rückgabe|rücksend|umtausch|beanstand|reklam|mahn|monat|woche|gültig|kündig|storn",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherDeadline();

    [GeneratedRegex(
        @"^(?:(?:zahl|kondition|skonto)\p{L}*\s*:?\s*)?(?<skonto>\d{1,3})\s*(?:tagen?|tage|tg|t)\.?\s*/\s*"
        + @"\d{1,2}(?:,\d{1,2})?\s*%\s*/\s*(?<tage>\d{1,3})\s*(?:(?:tage|tg|t)\b\.?)?(?:\s*netto)?\.?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ShortForm();

    /// <summary>
    /// Mit „ziel“ steht die Zahlung schon in der Formulierung selbst. Sonst
    /// muss <see cref="Payment"/> im selben Satz vorkommen.
    /// </summary>
    [GeneratedRegex(
        @"(?<ziel>\bzahlungsziel\w*\s*:?\s*(?:von\s+)?|\bzahlbar\s*:?\s*)(?<tage>\d{1,3})\s*(?:tagen|tage|tg)\b"
        + @"|\b(?:innerhalb|innert|binnen|in)\s+(?:von\s+)?(?:(?:der|den)\s+nächsten\s+)?(?<tage>\d{1,3})\s*(?:tagen|tage|tg)\b"
        + @"|^(?<ziel>(?:zahl\p{L}*\s*:?\s*)?)(?<tage>\d{1,3})\s*(?:tagen|tage|tg)\s+(?:(?:rein\s+)?netto(?:\s+kasse)?|ohne\s+(?:jeden\s+)?abzug)\.?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NetTerm();

    [GeneratedRegex(
        @"\bzahlbar|\bzahlung|\bzu\s+zahlen|überweis|begleich|\bfällig",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Payment();

    [GeneratedRegex(
        @"(?<![\d.,])(?<tage>\d{1,3})\s*(?:tagen|tage|tg)\.?\s+(?:(?:rein\s+)?netto|ohne\s+(?:jeden\s+)?abzug)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WithoutDeduction();

    [GeneratedRegex(
        @"\b(?:innerhalb|innert|binnen|in|von|nächsten)(?:\s+\d{1,3})?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BreaksInsideTerm();

    [GeneratedRegex(@"(?<=[\p{L}\d][.;!])\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Sentences();
}
