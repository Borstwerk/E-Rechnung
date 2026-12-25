using System.Globalization;
using System.Text.RegularExpressions;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Die Kopfdaten eines Rechnungsdokuments.</summary>
public sealed record DetectedDocument
{
    public DetectedValue<string>? InvoiceNumber { get; init; }
    public DetectedValue<string>? OrderReference { get; init; }
    public DetectedValue<string>? BuyerReference { get; init; }
    public DetectedValue<DateOnly>? IssueDate { get; init; }
    public DetectedValue<DateOnly>? DeliveryDate { get; init; }
    public DetectedValue<DateOnly>? BillingPeriodStart { get; init; }
    public DetectedValue<DateOnly>? BillingPeriodEnd { get; init; }
    public DetectedValue<DateOnly>? DueDate { get; init; }
    public DetectedValue<string>? Currency { get; init; }

    /// <summary>Nummer der Rechnung, auf die sich Storno oder Gutschrift bezieht.</summary>
    public DetectedValue<string>? PrecedingInvoiceNumber { get; init; }
    public DetectedValue<DateOnly>? PrecedingInvoiceDate { get; init; }
}

/// <summary>
/// Erkennt Rechnungsnummer, Datumsangaben und Währung.
///
/// Alle Werte werden ausschließlich über Schlüsselwörter zugeordnet. Ein
/// Muster allein genügt nie: In einer Rechnung stehen Dutzende Ziffernfolgen,
/// von denen genau eine die Rechnungsnummer ist.
/// </summary>
internal static partial class DocumentFieldDetector
{
    private static readonly string[] InvoiceNumberKeywords =
    [
        "rechnungsnummer", "rechnungs-nr", "rechnungsnr", "rechnung nr", "rechnung-nr",
        "invoice number", "invoice no", "invoice-no", "invoice nr", "belegnummer",
    ];

    /// <summary>
    /// Wörter, die eine Zeile als Fundstelle der Rechnungsnummer ausschließen.
    ///
    /// Ohne diese Sperre würde in "Telefon 0381 123456 - Kundennummer 4711"
    /// irgendeine Ziffernfolge zur Rechnungsnummer. Solche Verwechslungen sind
    /// der häufigste Weg, auf dem eine automatische Erkennung Schaden
    /// anrichtet.
    /// </summary>
    private static readonly string[] NumberBlockers =
    [
        "telefon", "telefax", "tel.", "fax", "mobil", "ust-id", "ust.-id", "umsatzsteuer",
        "steuernummer", "steuer-nr", "kundennummer", "kunden-nr", "kundennr", "seite",
        "iban", "bic", "auftragsnummer", "bestellnummer", "lieferschein",
    ];

    private static readonly string[] IssueDateKeywords =
        ["rechnungsdatum", "rechnung vom", "datum der rechnung", "invoice date", "belegdatum"];

    private static readonly string[] DeliveryDateKeywords =
        ["leistungsdatum", "lieferdatum", "leistungszeitpunkt", "liefer- und leistungsdatum", "leistung am"];

    private static readonly string[] DueDateKeywords =
        ["fällig am", "fällig am", "zahlbar bis", "fälligkeit", "fälligkeit", "due date", "zahlungsziel"];

    private static readonly string[] BillingPeriodKeywords =
        ["leistungszeitraum", "abrechnungszeitraum", "leistungsperiode", "service period"];

    private static readonly string[] MonthNames =
    [
        "januar", "februar", "märz", "april", "mai", "juni",
        "juli", "august", "september", "oktober", "november", "dezember",
    ];

    private static readonly string[] LocationDateBlockers =
    [
        "leistung", "liefer", "fällig", "zahlbar", "zahlungsziel",
        "vertrag", "bestellung", "auftrag", "beleg", "gültig",
    ];

    /// <summary>
    /// Fremde Belege. Steht ein nacktes „Datum“ direkt darunter, gehört es
    /// eher zu ihnen als zur Rechnung.
    /// </summary>
    private static readonly string[] ForeignDocumentTerms =
        ["bestell", "auftrag", "lieferschein", "vertrag", "angebot"];

    /// <summary>Beschriftungen desselben Blocks beginnen an derselben Kante.</summary>
    private const double SameLabelColumnToleranceInPoints = 5;

    /// <param name="lines">Alle Textzeilen des Dokuments.</param>
    /// <param name="kind">
    /// Was <see cref="InvoiceKindDetector"/> zu Storno, Korrektur oder
    /// Gutschrift gefunden hat. Dann stehen meist zwei Rechnungen im Dokument.
    /// </param>
    public static DetectedDocument Detect(
        IReadOnlyList<PdfTextLine> lines, DetectedKindFacts? kind = null)
    {
        DetectedNumbers numbers = kind is null or { Heading: KindHeading.None }
            ? DetectNumbers(lines)
            : DetectNumbers(kind);
        DetectedValue<DateOnly>? issueDate = numbers.IssueDate;
        (DetectedValue<DateOnly>? periodStart, DetectedValue<DateOnly>? periodEnd) =
            DetectBillingPeriod(lines);

        if (periodStart is null)
        {
            (periodStart, periodEnd) = DetectBillingMonth(lines);
        }

        DetectedValue<DateOnly>? deliveryDate = DetectDate(lines, DeliveryDateKeywords);

        // Ein eigenes Leistungsdatum oder ein Zeitraum ist genauer als der
        // Verweis auf das Rechnungsdatum.
        if (deliveryDate is null && periodStart is null)
        {
            deliveryDate = DetectDeliveryOnIssueDate(lines, issueDate);
        }

        return new DetectedDocument
        {
            InvoiceNumber = numbers.InvoiceNumber,
            PrecedingInvoiceNumber = numbers.PrecedingNumber,
            PrecedingInvoiceDate = numbers.PrecedingDate,
            OrderReference = DetectOrderReference(lines),
            BuyerReference = DetectLeitwegId(lines),
            IssueDate = issueDate,
            DeliveryDate = deliveryDate,
            BillingPeriodStart = periodStart,
            BillingPeriodEnd = periodEnd,
            DueDate = DetectDate(lines, DueDateKeywords),
            Currency = DetectCurrency(lines),
        };
    }

    private static DetectedNumbers DetectNumbers(IReadOnlyList<PdfTextLine> lines)
    {
        DetectedValue<string>? number = DetectInvoiceNumber(lines);

        return new DetectedNumbers(
            number,
            DetectDate(lines, IssueDateKeywords) ?? DetectUnlabelledIssueDate(lines, number is not null));
    }

    /// <summary>
    /// Trennt die eigene Nummer von der ursprünglichen. „Gutschrift Nr.“ gilt
    /// immer als eigene. Eine „Rechnungsnummer“ daneben meint die ursprüngliche
    /// Rechnung; steht sie allein da, ist sie die eigene. Ist die Zuordnung
    /// nur erschlossen, soll der Anwender sie prüfen.
    /// </summary>
    private static DetectedNumbers DetectNumbers(DetectedKindFacts kind)
    {
        (DetectedValue<string>? labelled, DetectedValue<DateOnly>? labelledDate, _, _) =
            DetectNumbers(kind.OwnLines);

        DetectedValue<string>? reference = kind.References is [var only] ? only : null;
        bool labelledIsOther = kind.OwnNumbers.Count > 0
                               && labelled is not null
                               && !kind.OwnNumbers.Any(own => IsSame(own, labelled));

        DetectedValue<string>? number = kind.OwnNumbers.Count switch
        {
            0 when reference is null => Uncertain(labelled),
            0 => labelled,
            1 => kind.OwnNumbers[0],
            _ => null,
        };

        if (number is not null && kind.References.Any(other => IsSame(other, number)))
        {
            number = null;
        }

        DetectedValue<string>? preceding = reference
            ?? (kind.References.Count == 0 && labelledIsOther ? Uncertain(labelled) : null);

        // Neben „Gutschriftdatum“ gehört ein „Rechnungsdatum“ zur anderen Rechnung.
        DetectedValue<DateOnly>? otherDate =
            kind.OwnDate is { } own && labelledDate is not null && labelledDate.Value != own.Value
                ? Uncertain(labelledDate)
                : null;

        return new DetectedNumbers(
            number,
            kind.OwnDate ?? (labelledIsOther ? Uncertain(labelledDate) : labelledDate),
            preceding,
            preceding is null ? null : kind.ReferenceDate ?? otherDate);
    }

    private static bool IsSame(DetectedValue<string> first, DetectedValue<string> second)
        => first.Value.Equals(second.Value, StringComparison.OrdinalIgnoreCase);

    private static DetectedValue<T>? Uncertain<T>(DetectedValue<T>? value)
        => value is { Confidence: DetectionConfidence.High }
            ? value with { Confidence = DetectionConfidence.Medium }
            : value;

    /// <summary>Nummer und Datum dieser und der ursprünglichen Rechnung.</summary>
    private sealed record DetectedNumbers(
        DetectedValue<string>? InvoiceNumber,
        DetectedValue<DateOnly>? IssueDate,
        DetectedValue<string>? PrecedingNumber = null,
        DetectedValue<DateOnly>? PrecedingDate = null);

    private static DetectedValue<string>? DetectInvoiceNumber(IReadOnlyList<PdfTextLine> lines)
    {
        var candidates = new List<DetectedValue<string>>();

        foreach (PdfTextLine line in lines)
        {
            string? keyword = DetectionParsers.FirstKeywordIn(line.Text, InvoiceNumberKeywords);

            if (keyword is null || ContainsBlocker(line.Text))
            {
                continue;
            }

            Match match = DetectionParsers.ReferenceNumber()
                .Match(DetectionParsers.AfterKeyword(line.Text, keyword));

            if (!match.Success)
            {
                continue;
            }

            string value = match.Groups["nr"].Value.Trim();

            if (DetectionParsers.LooksLikeDate(value))
            {
                continue;
            }

            candidates.Add(new DetectedValue<string>(
                value, DetectionConfidence.High, line.Text,
                $"Stand unmittelbar hinter \"{keyword}\"."));
        }

        foreach (PdfTextLine line in lines)
        {
            if (ContainsBlocker(line.Text))
            {
                continue;
            }

            foreach (PdfTextSegment segment in line.Segments)
            {
                string text = segment.Text.Trim();

                if (!TryAfterInvoiceHeading(text, out string remainder))
                {
                    continue;
                }

                Match match = DetectionParsers.ReferenceNumber().Match(remainder);

                if (!match.Success || match.Index != 0)
                {
                    continue;
                }

                string value = match.Groups["nr"].Value.Trim();
                string trailing = remainder[match.Length..].Trim(' ', ':', '-', '.', '#');

                if (trailing.Length > 0
                    || !value.Any(char.IsDigit)
                    || DetectionParsers.LooksLikeDate(value))
                {
                    continue;
                }

                candidates.Add(new DetectedValue<string>(
                    value, DetectionConfidence.High, segment.Text,
                    "Eindeutige Rechnungsüberschrift mit unmittelbar folgender Referenz."));
            }
        }

        if (candidates.Count == 0)
        {
            candidates.AddRange(DocumentNumberCandidates(lines));
        }

        DetectedValue<string>[] distinct =
        [
            .. candidates
                .GroupBy(candidate => candidate.Value, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First()),
        ];

        return distinct.Length == 1 ? distinct[0] : null;
    }

    /// <summary>
    /// „Beleg-Nr.“ sagt weniger als „Rechnungsnummer“. Sie zählt deshalb nur,
    /// wenn die Rechnung keine Rechnungsnummer nennt, die Beschriftung am
    /// Anfang eines Abschnitts steht und die Angabe eine Ziffer enthält.
    /// „Storno zu Beleg-Nr. …“ meint einen anderen Beleg.
    /// </summary>
    private static IEnumerable<DetectedValue<string>> DocumentNumberCandidates(
        IReadOnlyList<PdfTextLine> lines)
    {
        foreach (PdfTextLine line in lines.Where(line => !ContainsBlocker(line.Text)))
        {
            foreach (string text in PdfTextLabels.Of(line))
            {
                Match match = DocumentNumber().Match(text);

                if (match.Success
                    && match.Groups["nr"].Value is { } value
                    && value.Any(char.IsDigit)
                    && !DetectionParsers.LooksLikeDate(value))
                {
                    yield return new DetectedValue<string>(
                        value, DetectionConfidence.High, text,
                        "Stand unmittelbar hinter \"Beleg-Nr.\".");
                }
            }
        }
    }

    /// <summary>
    /// Die Bestellnummer des Kunden. Sie muss hinter ihrer Beschriftung stehen
    /// und eine Ziffer enthalten; zwei verschiedene heben sich auf.
    /// </summary>
    private static DetectedValue<string>? DetectOrderReference(IReadOnlyList<PdfTextLine> lines)
    {
        DetectedValue<string>[] distinct =
        [
            .. lines.SelectMany(PdfTextLabels.Of)
                .Select(text => OrderNumber().Match(text))
                .Where(match => match.Success
                                && match.Groups["nr"].Value.Any(char.IsDigit)
                                && !DetectionParsers.LooksLikeDate(match.Groups["nr"].Value))
                .Select(match => new DetectedValue<string>(
                    match.Groups["nr"].Value, DetectionConfidence.High, match.Value,
                    "Stand unmittelbar hinter der Beschriftung der Bestellung."))
                .DistinctBy(value => value.Value),
        ];

        return distinct.Length == 1 ? distinct[0] : null;
    }

    /// <summary>
    /// Die Leitweg-ID der Behörde. Sie muss hinter ihrer Beschriftung stehen und
    /// eine richtige Prüfziffer haben. Nennt die Rechnung zwei verschiedene, ist
    /// offen, welche gilt – auch dann, wenn nur eine davon stimmt.
    /// </summary>
    private static DetectedValue<string>? DetectLeitwegId(IReadOnlyList<PdfTextLine> lines)
    {
        DetectedValue<string>[] distinct =
        [
            .. lines.SelectMany(PdfTextLabels.Of)
                .Select(text => LabelledLeitwegId().Match(text))
                .Where(match => match.Success)
                .Select(match => new DetectedValue<string>(
                    match.Groups["id"].Value, DetectionConfidence.High, match.Value,
                    "Stand unmittelbar hinter \"Leitweg-ID\", die Prüfziffer stimmt."))
                .DistinctBy(value => value.Value, StringComparer.OrdinalIgnoreCase),
        ];

        return distinct.Length == 1 && LeitwegId.IsValid(distinct[0].Value) ? distinct[0] : null;
    }

    private static bool TryAfterInvoiceHeading(string text, out string remainder)
    {
        const string anchor = "rechnung";

        if (!text.StartsWith(anchor, StringComparison.OrdinalIgnoreCase)
            || text.Length == anchor.Length)
        {
            remainder = string.Empty;

            return false;
        }

        char separator = text[anchor.Length];

        if (!char.IsWhiteSpace(separator) && separator is not ':' and not '-' and not '#')
        {
            remainder = string.Empty;

            return false;
        }

        remainder = text[anchor.Length..].TrimStart(' ', ':', '-', '#');

        return remainder.Length > 0;
    }

    private static bool ContainsBlocker(string line)
    {
        string lower = line.ToLowerInvariant();

        return NumberBlockers.Any(b => lower.Contains(b, StringComparison.Ordinal));
    }

    private static DetectedValue<DateOnly>? DetectDate(
        IReadOnlyList<PdfTextLine> lines, string[] keywords)
    {
        for (int index = 0; index < lines.Count; index++)
        {
            PdfTextLine line = lines[index];
            string? keyword = DetectionParsers.FirstKeywordIn(line.Text, keywords);

            if (keyword is null)
            {
                continue;
            }

            if (DetectionParsers.TryParseFirstDate(
                    DetectionParsers.AfterKeyword(line.Text, keyword), out DateOnly sameLine))
            {
                return new DetectedValue<DateOnly>(
                    sameLine, DetectionConfidence.High, line.Text,
                    $"Stand unmittelbar hinter \"{keyword}\".");
            }

            // „Das Rechnungsdatum entspricht dem Leistungsdatum“ ist ein Satz
            // und keine Beschriftung für das Datum darunter. „Zahlungsziel: 14
            // Tage“ hat seinen Wert schon.
            if (DateComparison().IsMatch(line.Text) || PaymentTermDetector.NamesDays(line.Text))
            {
                continue;
            }

            // Manche Vorlagen setzen den Wert in die nächste Zeile. Der
            // Zusammenhang ist dann schwächer, deshalb nur mittlere Sicherheit.
            if (index + 1 < lines.Count
                && DetectionParsers.TryParseFirstDate(lines[index + 1].Text, out DateOnly nextLine))
            {
                return new DetectedValue<DateOnly>(
                    nextLine, DetectionConfidence.Medium, lines[index + 1].Text,
                    $"Stand in der Zeile unter \"{keyword}\".");
            }
        }

        return null;
    }

    /// <summary>
    /// Das Rechnungsdatum ohne eigene Beschriftung: als alleinstehendes
    /// „Datum: …“ oder als Orts- und Datumszeile. Beide Wege sind schwächer als
    /// ein ausdrückliches Rechnungsdatum und setzen eine erkannte
    /// Rechnungsnummer voraus. Widersprechen sie sich, bleibt das Feld leer.
    /// </summary>
    private static DetectedValue<DateOnly>? DetectUnlabelledIssueDate(
        IReadOnlyList<PdfTextLine> lines, bool hasInvoiceAnchor)
    {
        if (!hasInvoiceAnchor)
        {
            return null;
        }

        List<(DateOnly Date, string Source)> plain = PlainDateCandidates(lines);
        List<(DateOnly Date, string Source)> located = LocationDateCandidates(lines);

        if (plain.Count == 0)
        {
            return located.Count == 1
                ? new DetectedValue<DateOnly>(
                    located[0].Date, DetectionConfidence.Medium, located[0].Source,
                    "Einzige plausible Orts- und Datumszeile im Rechnungsdokument.")
                : null;
        }

        // Kopfdaten wiederholen sich auf Folgeseiten. Dasselbe Datum mehrfach
        // ist deshalb kein Widerspruch, zwei verschiedene sind einer.
        return plain.Concat(located).Select(candidate => candidate.Date).Distinct().Count() == 1
            ? new DetectedValue<DateOnly>(
                plain[0].Date, DetectionConfidence.Medium, plain[0].Source,
                "Einziges alleinstehendes \"Datum\" im Rechnungsdokument.")
            : null;
    }

    /// <summary>
    /// Sammelt „Datum: 12.08.2026“. Beschriftung und Wert stehen entweder in
    /// einem Abschnitt oder, bei weit gesetzten Werten, in zwei benachbarten.
    /// </summary>
    private static List<(DateOnly Date, string Source)> PlainDateCandidates(
        IReadOnlyList<PdfTextLine> lines)
    {
        var candidates = new List<(DateOnly Date, string Source)>();

        for (int index = 0; index < lines.Count; index++)
        {
            IReadOnlyList<PdfTextSegment> segments = lines[index].Segments;

            for (int position = 0; position < segments.Count; position++)
            {
                string text = segments[position].Text.Trim();

                if (position + 1 < segments.Count
                    && text.TrimEnd(':').Equals("Datum", StringComparison.OrdinalIgnoreCase))
                {
                    text += " " + segments[position + 1].Text.Trim();
                }

                Match match = PlainDateLine().Match(text);

                if (match.Success
                    && DetectionParsers.TryParseFirstDate(match.Groups["date"].Value, out DateOnly date)
                    && !FollowsForeignDocument(lines, index, segments[position].Left))
                {
                    candidates.Add((date, text));
                }
            }
        }

        return candidates;
    }

    private static bool FollowsForeignDocument(
        IReadOnlyList<PdfTextLine> lines, int index, double left)
    {
        PdfTextSegment? above = lines
            .Take(index)
            .Reverse()
            .TakeWhile(line => line.PageNumber == lines[index].PageNumber)
            .SelectMany(line => line.Segments)
            .FirstOrDefault(segment =>
                Math.Abs(segment.Left - left) <= SameLabelColumnToleranceInPoints);

        return above is not null
               && ForeignDocumentTerms.Any(term =>
                   above.Text.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static List<(DateOnly Date, string Source)> LocationDateCandidates(
        IReadOnlyList<PdfTextLine> lines)
    {
        var candidates = new List<(DateOnly Date, string Source)>();

        foreach (PdfTextSegment segment in lines.SelectMany(line => line.Segments))
        {
            string text = segment.Text.Trim();
            string lower = text.ToLowerInvariant();

            if (LocationDateBlockers.Any(blocker => lower.Contains(blocker, StringComparison.Ordinal)))
            {
                continue;
            }

            Match match = LocationDateLine().Match(text);

            if (match.Success
                && DetectionParsers.TryParseFirstDate(match.Groups["date"].Value, out DateOnly date))
            {
                candidates.Add((date, segment.Text));
            }
        }

        return candidates;
    }

    private static (DetectedValue<DateOnly>? Start, DetectedValue<DateOnly>? End)
        DetectBillingPeriod(IReadOnlyList<PdfTextLine> lines)
    {
        var candidates = new List<(DateOnly Start, DateOnly End, string Source, string Keyword)>();

        foreach (PdfTextLine line in lines)
        {
            string? keyword = DetectionParsers.FirstKeywordIn(line.Text, BillingPeriodKeywords);

            if (keyword is null
                || !DetectionParsers.TryParseDateRange(
                    DetectionParsers.AfterKeyword(line.Text, keyword),
                    out DateOnly start, out DateOnly end))
            {
                continue;
            }

            candidates.Add((start, end, line.Text, keyword));
        }

        (DateOnly Start, DateOnly End, string Source, string Keyword)[] distinct =
        [
            .. candidates
                .GroupBy(candidate => (candidate.Start, candidate.End))
                .Select(group => group.First()),
        ];

        if (distinct.Length != 1)
        {
            return (null, null);
        }

        var candidate = distinct[0];
        string reason = $"Stand unmittelbar hinter \"{candidate.Keyword}\".";

        return (
            new DetectedValue<DateOnly>(
                candidate.Start, DetectionConfidence.High, candidate.Source, reason),
            new DetectedValue<DateOnly>(
                candidate.End, DetectionConfidence.High, candidate.Source, reason));
    }

    /// <summary>
    /// „Leistungsmonat: Dezember 2026“ meint den ganzen Monat. Ohne Jahr oder
    /// mit weiteren Angaben dahinter bleibt der Zeitraum leer.
    /// </summary>
    private static (DetectedValue<DateOnly>? Start, DetectedValue<DateOnly>? End)
        DetectBillingMonth(IReadOnlyList<PdfTextLine> lines)
    {
        var months = new List<(DateOnly Start, string Source)>();

        foreach (string text in lines.SelectMany(PdfTextLabels.Of))
        {
            Match match = BillingMonth().Match(text);

            if (!match.Success)
            {
                continue;
            }

            int month = match.Groups["name"].Success
                ? Array.IndexOf(MonthNames, match.Groups["name"].Value.ToLowerInvariant()) + 1
                : int.Parse(match.Groups["m"].Value, CultureInfo.InvariantCulture);
            int year = int.Parse(match.Groups["y"].Value, CultureInfo.InvariantCulture);

            months.Add((new DateOnly(year, month, 1), text));
        }

        if (months.Select(month => month.Start).Distinct().Count() != 1)
        {
            return (null, null);
        }

        (DateOnly start, string source) = months[0];
        const string reason = "Stand unmittelbar hinter \"Leistungsmonat\".";

        return (
            new DetectedValue<DateOnly>(start, DetectionConfidence.High, source, reason),
            new DetectedValue<DateOnly>(
                start.AddMonths(1).AddDays(-1), DetectionConfidence.High, source, reason));
    }

    /// <summary>
    /// Übernimmt das Rechnungsdatum als Leistungsdatum, wenn die Rechnung
    /// beide ausdrücklich gleichsetzt.
    ///
    /// Der Satz kann ein stehender Vordruck sein. Er liefert deshalb nur einen
    /// Wert zur Prüfung, und jede Einschränkung daneben hebt ihn auf.
    /// </summary>
    private static DetectedValue<DateOnly>? DetectDeliveryOnIssueDate(
        IReadOnlyList<PdfTextLine> lines, DetectedValue<DateOnly>? issueDate)
    {
        if (issueDate is null)
        {
            return null;
        }

        for (int index = 0; index < lines.Count; index++)
        {
            if (lines[index].Segments.Any(segment => DeliveryOnIssueDate().IsMatch(segment.Text.Trim()))
                && !lines.Skip(index - 1).Take(index == 0 ? 2 : 3)
                    .Any(line => Reservation().IsMatch(line.Text)))
            {
                return new DetectedValue<DateOnly>(
                    issueDate.Value, DetectionConfidence.Medium, lines[index].Text,
                    "Die Rechnung setzt Leistungs- und Rechnungsdatum gleich.");
            }
        }

        return null;
    }

    private static DetectedValue<string>? DetectCurrency(IReadOnlyList<PdfTextLine> lines)
    {
        foreach (PdfTextLine line in lines)
        {
            if (line.Text.Contains('€', StringComparison.Ordinal)
                || line.Text.Contains("EUR", StringComparison.Ordinal))
            {
                return new DetectedValue<string>(
                    "EUR", DetectionConfidence.High, line.Text,
                    "Währungszeichen im Dokument gefunden.");
            }
        }

        return null;
    }

    [GeneratedRegex(
        @"^(?<place>[A-Za-zÄÖÜäöüß][A-Za-zÄÖÜäöüß.'\-\s]{1,60}),\s*(?<date>\d{1,2}\.\d{1,2}\.\d{4})$",
        RegexOptions.CultureInvariant)]
    private static partial Regex LocationDateLine();

    [GeneratedRegex(
        @"^datum\s*:?\s*(?<date>\d{1,2}\.\d{1,2}\.(?:\d{4}|\d{2})|\d{4}-\d{2}-\d{2})$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex PlainDateLine();

    [GeneratedRegex(
        @"^beleg\s*-?\s*nr\b[.:\s]*(?<nr>[A-Za-z0-9][A-Za-z0-9\-/_.]{2,29})$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DocumentNumber();

    [GeneratedRegex(
        @"^(?:ihre\s+)?(?:kunden-?)?bestell(?:ung|nummer|\s*-?\s*nr\b\.?)(?:\s*-?\s*(?:nr\b\.?|nummer))?[:\s]*(?<nr>[A-Za-z0-9][A-Za-z0-9\-/_.]{0,29})(?:\s+vom\s+\S+)?$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex OrderNumber();

    /// <summary>
    /// „Leitweg-ID“ mit direkt folgendem Wert. Den Aufbau prüft danach
    /// <see cref="LeitwegId"/>; „Unsere Leitweg-ID“ gehört dem Absender.
    /// </summary>
    [GeneratedRegex(
        @"(?<!unsere\s+)\bleitweg\s*-?\s*id\b[\s:)#]{0,6}(?<id>[0-9]{2,12}(?:-[A-Za-z0-9]{1,30})?-[0-9]{2})(?![\w-])",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LabelledLeitwegId();

    [GeneratedRegex(
        @"^leistungsmonat\s*:?\s*(?:(?<name>januar|februar|märz|april|mai|juni|juli|august|september|oktober|november|dezember)\s+|(?<m>0?[1-9]|1[0-2])\s*/\s*)(?<y>20\d{2})$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex BillingMonth();

    private const string IssueDateTerm = @"(?:rechnungsdatum|datum\s+der\s+rechnung)";

    private const string DeliveryDateTerm =
        @"(?:(?:liefer-?\s*(?:/|und)\s*)?leistungsdatum|lieferdatum)";

    private const string DateEquality =
        @"\s*(?:entspricht|=|ist\s+gleich)\s*(?:de[mr]\s+)?";

    /// <summary>Ein vollständiger Satz, der beide Daten gleichsetzt.</summary>
    [GeneratedRegex(
        @"(?:^|[.!(]\s*)(?:das\s+)?(?:"
        + IssueDateTerm + DateEquality + DeliveryDateTerm + "|"
        + DeliveryDateTerm + DateEquality + IssueDateTerm
        + @")\s*(?:[.!)]|$)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DeliveryOnIssueDate();

    /// <summary>Setzt die Zeile Rechnungs- und Leistungsdatum überhaupt in Beziehung?</summary>
    [GeneratedRegex(
        @"^(?=.*" + IssueDateTerm + ")(?=.*" + DeliveryDateTerm + @").*(?:entspricht|=|gleich)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DateComparison();

    [GeneratedRegex(
        @"\b(?:sofern|soweit|falls|wenn|außer|ansonsten)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Reservation();
}
