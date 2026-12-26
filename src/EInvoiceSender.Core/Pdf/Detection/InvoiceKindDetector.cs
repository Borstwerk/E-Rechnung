using System.Text.RegularExpressions;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Was die Überschrift über die Art der Rechnung sagt.</summary>
internal enum KindHeading
{
    /// <summary>Kein Hinweis auf Storno, Korrektur oder Gutschrift.</summary>
    None,

    /// <summary>Storno oder Korrektur.</summary>
    Correction,

    /// <summary>Gutschrift.</summary>
    CreditNote,

    /// <summary>Beides zugleich.</summary>
    Ambiguous,
}

/// <summary>Überschrift, eigene Nummer und der Verweis auf die ursprüngliche Rechnung.</summary>
internal sealed record DetectedKindFacts
{
    public static DetectedKindFacts None { get; } = new();

    public KindHeading Heading { get; init; }

    /// <summary>Nummern hinter „Gutschrift Nr.“, „Storno-Nr.“ und Ähnlichem.</summary>
    public IReadOnlyList<DetectedValue<string>> OwnNumbers { get; init; } = [];

    /// <summary>Das Datum hinter „Gutschriftdatum“, „Stornodatum“ und Ähnlichem.</summary>
    public DetectedValue<DateOnly>? OwnDate { get; init; }

    /// <summary>Nummern hinter „zu Rechnung“ und Ähnlichem.</summary>
    public IReadOnlyList<DetectedValue<string>> References { get; init; } = [];

    public DetectedValue<DateOnly>? ReferenceDate { get; init; }

    /// <summary>Das Dokument ohne die Stellen, die eine andere Rechnung meinen.</summary>
    public IReadOnlyList<PdfTextLine> OwnLines { get; init; } = [];
}

/// <summary>
/// Erkennt Storno, Korrektur und Gutschrift (ER-050-DET-01).
///
/// Gelesen wird nur eine Überschrift oder Nummernbeschriftung über der
/// Positionstabelle. Ein Satz im Fließtext oder eine Position namens
/// „Gutschrift“ zählt nicht. Ob daraus ein Vorschlag wird, entscheiden erst
/// die Vorzeichen der Beträge.
/// </summary>
internal static partial class InvoiceKindDetector
{
    public static DetectedKindFacts Detect(IReadOnlyList<PdfTextLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        Match[] headings =
        [
            .. LinesAboveTable(lines)
                .SelectMany(PdfTextLabels.Of)
                .Select(text => HeadingLine().Match(text))
                .Where(match => match.Success),
        ];

        bool correction = headings.Any(match => match.Groups["storno"].Success);
        bool credit = headings.Any(match => match.Groups["gutschrift"].Success);

        if (!correction && !credit)
        {
            return DetectedKindFacts.None;
        }

        Match[] references =
        [
            .. lines.SelectMany(PdfTextLabels.Of).SelectMany(text => Reference().Matches(text)),
        ];

        return new DetectedKindFacts
        {
            Heading = (correction, credit) switch
            {
                (true, true) => KindHeading.Ambiguous,
                (true, false) => KindHeading.Correction,
                _ => KindHeading.CreditNote,
            },
            OwnNumbers = Numbers(headings, "Stand unmittelbar hinter der Überschrift oder ihrer Nummer."),
            OwnDate = OnlyDate(
                [.. headings, .. lines.SelectMany(PdfTextLabels.Of).Select(text => OwnDateLine().Match(text))],
                "Datum dieser Rechnung."),
            References = Numbers(references, "Verweis auf eine andere Rechnung."),
            ReferenceDate = OnlyDate(references, "Datum der anderen Rechnung."),
            OwnLines = [.. lines.Select(WithoutReferences).Where(line => line.Segments.Count > 0)],
        };
    }

    /// <summary>
    /// Der Vorschlag nach der Tabelle in ER-050-DET-01. <see langword="null"/>
    /// heißt: Der Anwender muss selbst wählen.
    /// </summary>
    public static DetectedValue<InvoiceKind>? Suggest(DetectedKindFacts facts, DetectedTotals totals)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(totals);

        int sign = Math.Sign((totals.Gross ?? totals.Payable ?? totals.Net)?.Value ?? 0m);

        return (facts.Heading, sign) switch
        {
            (KindHeading.Correction, < 0) => Uncertain(InvoiceKind.Cancellation),
            (KindHeading.CreditNote, > 0) => Uncertain(InvoiceKind.CreditNote),
            _ => null,
        };

        static DetectedValue<InvoiceKind> Uncertain(InvoiceKind kind)
            => new(kind, DetectionConfidence.Medium, null, "Überschrift und Vorzeichen passen zusammen.");
    }

    /// <summary>
    /// Ohne erkannten Tabellenkopf endet der Bereich vor der ersten Zeile mit
    /// einem Betrag, spätestens mit der ersten Seite.
    /// </summary>
    private static IEnumerable<PdfTextLine> LinesAboveTable(IReadOnlyList<PdfTextLine> lines)
        => PositionDetector.FindHeader(lines) is { } header
            ? lines.TakeWhile(line => line.PageNumber < header.PageNumber
                                      || (line.PageNumber == header.PageNumber && line.Top < header.Top))
            : lines.TakeWhile(line => line.PageNumber == 1 && !PositionTablePages.HasAmount(line));

    private static DetectedValue<string>[] Numbers(IEnumerable<Match> matches, string reason)
        =>
        [
            .. matches
                .Where(match => match.Groups["nr"].Success)
                .Select(match => (Number: match.Groups["nr"].Value.TrimEnd('.', '-', '/'), match.Value))
                .Where(item => !DetectionParsers.LooksLikeDate(item.Number))
                .Select(item => new DetectedValue<string>(
                    item.Number, DetectionConfidence.High, item.Value, reason))
                .DistinctBy(value => value.Value, StringComparer.OrdinalIgnoreCase),
        ];

    /// <summary>Zwei verschiedene Daten heben sich auf.</summary>
    private static DetectedValue<DateOnly>? OnlyDate(IEnumerable<Match> matches, string reason)
    {
        var dates = new Dictionary<DateOnly, string>();

        foreach (Match match in matches.Where(match => match.Groups["datum"].Success))
        {
            if (DetectionParsers.TryParseFirstDate(match.Groups["datum"].Value, out DateOnly date))
            {
                dates.TryAdd(date, match.Value);
            }
        }

        return dates.Count == 1
            ? new DetectedValue<DateOnly>(
                dates.Keys.Single(), DetectionConfidence.High, dates.Values.Single(), reason)
            : null;
    }

    /// <summary>
    /// Entfernt Abschnitte, die von einer anderen Rechnung sprechen. Steht ihr
    /// Wert mit Abstand daneben, gehört er dazu.
    /// </summary>
    private static PdfTextLine WithoutReferences(PdfTextLine line)
    {
        var kept = new List<PdfTextSegment>();

        for (int index = 0; index < line.Segments.Count; index++)
        {
            string text = line.Segments[index].Text.Trim();

            if (!OtherInvoice().IsMatch(text))
            {
                kept.Add(line.Segments[index]);
                continue;
            }

            if (index + 1 < line.Segments.Count
                && Reference().Matches(text + " " + line.Segments[index + 1].Text.Trim())
                    .Any(match => match.Index + match.Length > text.Length + 1))
            {
                index++;
            }
        }

        return kept.Count == line.Segments.Count
            ? line
            : line with { Text = string.Join(' ', kept.Select(segment => segment.Text)), Segments = kept };
    }

    private const string Date = @"(?<datum>\d{1,2}\.\d{1,2}\.(?:\d{4}|\d{2})|\d{4}-\d{2}-\d{2})";

    private const string Number = @"(?<nr>(?=[\w\-/.]*\d)[A-Za-z0-9][\w\-/.]{2,29})";

    private const string NumberLabel = @"s?\s*-?\s*(?:nr\b\.?|nummer\b)";

    /// <summary>
    /// „Storno Rechnung RE-1“ mit Leerzeichen und „Korrigierte Rechnung RE-1“
    /// sagen nicht, wessen Nummer folgt. Sie zählen als Überschrift, ihre
    /// Nummer aber nicht.
    /// </summary>
    [GeneratedRegex(
        @"^(?:(?:betreff|belegart|beleg|dokument)\s*:\s*)?(?:"
        + @"(?<storno>storno\s+rechnung|(?:korrigierte|berichtigte)\s+rechnung)(?:" + NumberLabel
        + @")?[\s:#]*[\w\-/.]*(?:\s+vom\s+\S+)?"
        + @"|(?:(?<storno>(?:teil-?)?storno(?:-?rechnung|beleg)?|(?:teil-?)?stornierung|(?:teil-?)?rechnungsstorno"
        + @"|(?:rechnungs-?)?korrektur(?:-?rechnung|beleg)?|rechnungsberichtigung)"
        + @"|(?<gutschrift>(?:kaufmännische\s+)?(?:rechnungs-?|teil-?)?gutschrift(?:sbeleg|sanzeige)?))"
        + "(?:" + NumberLabel + @")?(?:[\s:#–-]*" + Number + @")?(?:,?\s*(?:vom|v\.)\s*" + Date + ")?"
        + @"(?:\s*[(:–-]?\s*(?:zu[rm]?|der|für)\s+(?:(?:unsere[rn]?|ihre[rn]?|der|die|ursprünglichen?)\s+)?"
        + @"(?:rechnung(?:" + NumberLabel + @")?[\s:#]*)?(?=[\w\-/.]*\d)[\w\-/.]{3,30}(?:,?\s*vom\s+\S+)?)?"
        + @")\s*[:).]?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeadingLine();

    [GeneratedRegex(
        @"^(?:(?:gutschrifts?|storno|stornierungs|stornorechnungs|korrektur|korrekturrechnungs)\s*-?\s*datum"
        + @"|datum\s+der\s+(?:gutschrift|stornierung|stornorechnung|korrektur|korrekturrechnung))\s*:?\s*"
        + Date + "$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OwnDateLine();

    private const string Pointer =
        @"(?<!datum\s+)\b(?:zu[rm]?|der|die|für|von|ersetzt|storniert|korrigiert|berichtigt|betrifft|betr\.|bezug"
        + @"|unsere[rn]?|ihre[rn]?|ursprüngliche[nrs]?|stornierte[nr]?|original|ursprungs|bezugs|referenz)";

    /// <summary>„zu Rechnung RE-1 vom 01.12.2026“, „Originalrechnung: RE-1“, „Storno zu RE-1“.</summary>
    [GeneratedRegex(
        "(?:" + Pointer + @"\s*[:-]?\s*(?:(?:unsere[rn]?|ihre[rn]?|der|die|ursprünglichen?|original)\s*-?\s*){0,2}"
        + "rechnung(?:"
        + @"sdatum\s*:?\s*" + Date
        + @"|(?:" + NumberLabel + @")?(?!\p{L})[\s:#]*(?:"
        + Number + @"(?:\s*[,(]?\s*(?:vom|v\.)\s*" + Date + @")?"
        + @"|vom\s+" + Date + @"(?:\s*[,(]?\s*(?:nr\.?\s*)?" + Number + ")?))"
        + @"|\brechnungs(?:bezug|referenz)\s*:?\s*" + Number + @"(?:\s*[,(]?\s*(?:vom|v\.)\s*" + Date + ")?"
        + @"|\b(?:storno|korrektur|gutschrift)\w*\s+zu[rm]?\s+(?=\S{4})" + Number
        + @"(?![\w%]|\s*%)(?:\s*[,(]?\s*(?:vom|v\.)\s*" + Date + ")?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Reference();

    /// <summary>
    /// Spricht der Text von einer anderen Rechnung oder ist das offen? Seine
    /// Nummer darf dann nicht zur eigenen werden.
    /// </summary>
    [GeneratedRegex(
        "(?:" + Pointer + @"|\b(?:storno|korrigierte[nr]?|berichtigte[nr]?))\s*[:-]?\s*"
        + @"(?:(?:unsere[rn]?|ihre[rn]?|der|die|ursprünglichen?|original)\s*-?\s*){0,2}rechnung"
        + @"|\brechnungs(?:bezug|referenz)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherInvoice();
}
