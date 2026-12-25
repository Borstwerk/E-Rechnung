using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Eine vollständig erkannte Rechnungsposition. Der explizite Gesamtpreis
/// bleibt reine Evidenz und wird nicht zu einem zweiten Rechnungsfeld.
/// </summary>
/// <param name="UnitCode">
/// Die Mengeneinheit – oder <see langword="null"/>, wenn die Rechnung gar
/// keine nennt.
///
/// **Diese drei Fälle dürfen nie zusammenfallen:** eine vorhandene und
/// verstandene Einheit ergibt einen Code; eine im Dokument nicht vorhandene
/// Einheit ergibt <see langword="null"/>; eine vorhandene, aber nicht
/// unterstützte Einheit verwirft die gesamte Tabelle und erreicht diesen Typ
/// nie. Ein Platzhalter wie <c>"XXX"</c> oder ein stiller <c>"C62"</c> würde
/// den zweiten und den dritten Fall verwechseln – und zwar in der Richtung,
/// die eine falsche Rechnung erzeugt.
/// </param>
/// <param name="AllowanceAmount">
/// Der Rabatt der Position in Euro, auch wenn die PDF ihn in Prozent nennt.
/// </param>
internal sealed record DetectedInvoiceLine(
    int Number,
    string Name,
    string? Description,
    decimal Quantity,
    string? UnitCode,
    decimal NetUnitPrice,
    decimal? ExplicitLineTotal,
    VatCategory VatCategory,
    decimal VatRate,
    IReadOnlyList<string> Evidence,
    decimal AllowanceAmount = 0m);

/// <summary>Das isolierte Phase-A-Ergebnis einer vollständigen Tabelle.</summary>
internal sealed record PositionDetectionResult
{
    public static PositionDetectionResult Empty { get; } = new();

    public static PositionDetectionResult Rejected(PositionRejection reason) => new() { Rejection = reason };

    /// <summary>Warum es keine Positionen gibt. Leer, wenn welche da sind.</summary>
    public PositionRejection Rejection { get; init; }

    public IReadOnlyList<DetectedInvoiceLine> Lines { get; init; } = [];
    public int? PageNumber { get; init; }
    public string? HeaderText { get; init; }

    public bool HasPositions => Lines.Count > 0;

    /// <summary>Rabatt und Zuschläge auf die ganze Rechnung, die in der Rechenprobe aufgehen.</summary>
    public IReadOnlyList<DetectedAllowanceCharge> AllowancesAndCharges { get; init; } = [];

    /// <summary>
    /// Die Summen unterhalb von Rabatt und Zuschlägen, falls es solche gibt.
    /// Sie stammen allein aus der PDF; aus Positionen wird nichts korrigiert.
    /// </summary>
    public DetectedTotals? Totals { get; init; }
}

/// <summary>
/// Erkennt ausschließlich eine eng begrenzte Positionstabelle. Sie darf sich
/// über mehrere Seiten ziehen, wenn jede ihren Kopf wiederholt
/// (<see cref="PositionTablePages"/>). Weitere Dokumentseiten dürfen
/// Begleittext, aber keinen zweiten Tabellenkörper tragen.
/// </summary>
internal static partial class PositionDetector
{
    private const decimal DocumentTotalTolerance = 0.02m;
    private const double MaximumDescriptionContinuationDistanceInPoints = 24d;
    private const double MaximumCurrencyRowDistanceInPoints = 24d;
    private const double MaximumHeaderRowDistanceInPoints = 24d;

    /// <summary>
    /// Größter Abstand zwischen zwei Wörtern desselben Textes. Was
    /// weiter auseinandersteht, gehört zu verschiedenen Spalten.
    /// </summary>
    private const double MaximumWordGapInPoints = 6d;

    private const string HourColumnLabel = "stunden";
    private const string HourUnitCode = "HUR";

    private static readonly FrozenDictionary<string, string> UnitMappings =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["c62"] = "C62",
            ["stk"] = "C62",
            ["stueck"] = "C62",
            ["stück"] = "C62",
            ["hur"] = "HUR",
            ["h"] = "HUR",
            ["std"] = "HUR",
            ["stunde"] = "HUR",
            ["stunden"] = "HUR",
            ["kgm"] = "KGM",
            ["kg"] = "KGM",
            ["kilogramm"] = "KGM",
            ["mtr"] = "MTR",
            ["m"] = "MTR",
            ["meter"] = "MTR",
            ["min"] = "MIN",
            ["minute"] = "MIN",
            ["minuten"] = "MIN",
            ["tag"] = "DAY",
            ["tage"] = "DAY",
            ["woche"] = "WEE",
            ["wochen"] = "WEE",
            ["monat"] = "MON",
            ["monate"] = "MON",
            ["km"] = "KMT",
            ["kilometer"] = "KMT",
            ["m2"] = "MTK",
            ["qm"] = "MTK",
            ["m3"] = "MTQ",
            ["cbm"] = "MTQ",
            ["l"] = "LTR",
            ["liter"] = "LTR",
            ["t"] = "TNE",
            ["tonne"] = "TNE",
            ["tonnen"] = "TNE",
            ["psch"] = "LS",
            ["pausch"] = "LS",
            ["pauschal"] = "LS",
            ["pauschale"] = "LS",
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly HeaderAlias[] BaseHeaderAliases =
    [
        Alias(ColumnRole.Position, "pos"),
        Alias(ColumnRole.Position, "position"),
        Alias(ColumnRole.Position, "nr"),
        Alias(ColumnRole.ArticleNumber, "artnr"),
        Alias(ColumnRole.ArticleNumber, "artikelnummer"),
        Alias(ColumnRole.ArticleNumber, "artikelnr"),
        Alias(ColumnRole.ArticleNumber, "artikel", "nr"),
        Alias(ColumnRole.Description, "beschreibung"),
        Alias(ColumnRole.Description, "bezeichnung"),
        Alias(ColumnRole.Description, "leistung"),
        Alias(ColumnRole.Description, "artikelbeschreibung"),
        Alias(ColumnRole.Description, "namebeschreibung"),
        Alias(ColumnRole.Description, "text"),
        Alias(ColumnRole.Description, "artikel"),
        Alias(ColumnRole.Description, "artikelbezeichnung"),
        Alias(ColumnRole.Description, "leistungsbeschreibung"),
        Alias(ColumnRole.Description, "beschreibungleistung"),
        CloseAlias(ColumnRole.Description, "beschreibung", "/", "leistung"),
        Alias(ColumnRole.Quantity, "menge"),
        Alias(ColumnRole.Quantity, "anzahl"),
        Alias(ColumnRole.Quantity, HourColumnLabel),
        Alias(ColumnRole.Unit, "einheit"),
        Alias(ColumnRole.Unit, "einh"),
        Alias(ColumnRole.Unit, "me"),

        // Lieferscheinnahe Rechnungen führen ein Lieferdatum je Position. Die
        // Spalte erzeugt kein Rechnungsfeld – sie muss nur benannt sein, damit
        // die Spaltengrenzen eindeutig bleiben. Das ist ausdrücklich keine
        // allgemeine Nachsicht gegenüber unbekannten Spalten: Jede andere
        // unbekannte Beschriftung verwirft die Tabelle weiterhin.
        Alias(ColumnRole.DeliveryDate, "lieferdatum"),

        Alias(ColumnRole.UnitPrice, "einzelpreis"),
        Alias(ColumnRole.UnitPrice, "ep"),
        Alias(ColumnRole.UnitPrice, "epreis"),
        Alias(ColumnRole.UnitPrice, "nettoeinzelpreis"),
        Alias(ColumnRole.UnitPrice, "netto", "einzelpreis"),
        Alias(ColumnRole.UnitPrice, "preis"),
        Alias(ColumnRole.UnitPrice, "preis", "in", "€"),
        Alias(ColumnRole.UnitPrice, "stundensatz"),
        CloseAlias(ColumnRole.UnitPrice, "einzelpreis", "netto"),
        Alias(ColumnRole.Allowance, "rabatt"),
        CloseAlias(ColumnRole.Allowance, "rabatt", "%"),
        CloseAlias(ColumnRole.Allowance, "rabatt", "in", "%"),
        Alias(ColumnRole.Allowance, "rab"),
        CloseAlias(ColumnRole.Allowance, "rab", "%"),
        Alias(ColumnRole.Allowance, "nachlass"),
        CloseAlias(ColumnRole.Allowance, "nachlass", "%"),
        CloseAlias(ColumnRole.Allowance, "nachlass", "in", "%"),
        Alias(ColumnRole.LineTotal, "gesamt"),
        Alias(ColumnRole.LineTotal, "gesamtpreis"),
        Alias(ColumnRole.LineTotal, "gesamt", "preis"),
        Alias(ColumnRole.LineTotal, "betrag"),
        Alias(ColumnRole.LineTotal, "netto"),
        Alias(ColumnRole.LineTotal, "summe"),
        Alias(ColumnRole.LineTotal, "gpreis"),
        CloseAlias(ColumnRole.LineTotal, "gesamt", "netto"),
        CloseAlias(ColumnRole.LineTotal, "gesamtpreis", "netto"),
        Alias(ColumnRole.Vat, "mwst"),
        Alias(ColumnRole.Vat, "mwst", "%"),
        Alias(ColumnRole.Vat, "ust"),
        Alias(ColumnRole.Vat, "ust", "%"),
        Alias(ColumnRole.Vat, "ust", "in", "%"),
        Alias(ColumnRole.Vat, "mwst", "in", "%"),
        Alias(ColumnRole.Vat, "steuersatz"),
        Alias(ColumnRole.Vat, "steuersatz", "%"),
        Alias(ColumnRole.Vat, "%"),

        // Kontrollbeträge je Position. Sie erzeugen kein Rechnungsfeld – sie
        // müssen stimmen, sonst ist die Tabelle nicht verstanden.
        Alias(ColumnRole.LineVatAmount, "ust", "in", "€"),
        Alias(ColumnRole.LineVatAmount, "mwst", "in", "€"),
        Alias(ColumnRole.LineGrossTotal, "brutto"),
    ];

    /// <summary>
    /// Der Euro als Zusatz einer Betragsspalte, etwa „Einzelpreis (EUR)“.
    /// Eine andere Währung steht hier absichtlich nicht: Sie bleibt ein
    /// unbekanntes Wort und verwirft die Tabelle.
    /// </summary>
    private static readonly string[][] CurrencySuffixes =
    [
        ["€"],
        ["eur"],
        ["in", "€"],
        ["in", "eur"],
        ["/", "€"],
        ["/", "eur"],
    ];

    private static readonly HeaderAlias[] HeaderAliases =
    [
        .. BaseHeaderAliases,
        .. BaseHeaderAliases
            .Where(alias => alias.Role is ColumnRole.UnitPrice or ColumnRole.LineTotal
                            || (alias.Role == ColumnRole.Allowance && !alias.Tokens.Contains("%")))
            .SelectMany(alias => CurrencySuffixes.Select(suffix => alias with
            {
                Tokens = [.. alias.Tokens, .. suffix],
                CloseFrom = Math.Min(alias.CloseFrom, alias.Tokens.Length),
            })),
    ];

    private static readonly string[][] UnsupportedHeaderAliases =
    [
        ["zuschlag"],
        ["preisbasismenge"],
    ];

    private static readonly string[] EndMarkers =
    [
        "gesamt netto",
        "summe netto",
        "nettosumme",
        "nettobetrag",
        "zwischensumme",
        "umsatzsteuer",
        "mehrwertsteuer",
        "gesamt brutto",
        "gesamtbetrag",
        "rechnungsbetrag",
        "gesamtsumme",
        "zahlbetrag",
        "zu zahlen",
        "bruttobetrag",
        "endsumme",
    ];

    private static readonly string[] DescriptionExclusions =
    [
        "bankverbindung",
        "iban",
        "bic",
        "swift",
        "rechnungsnummer",
        "rechnungsnr",
        "rechnungsdatum",
        "bestellnummer",
        "bestellnr",
        "kundennummer",
        "kundennr",
        "leistungsdatum",
        "fälligkeit",
        "fälligkeitsdatum",
        "zahlungsziel",
        "steuernummer",
        "ust-id",
        "ust id",
        "zahlungsbedingungen",
        "vielen dank",
    ];

    /// <param name="lines">Alle Textzeilen des Dokuments.</param>
    /// <param name="totals">Die unabhängig erkannten Dokumentsummen.</param>
    /// <param name="smallBusiness">
    /// Beruft sich das Dokument auf § 19 UStG
    /// (<see cref="SmallBusinessNoteDetector"/>)? Dann sind alle Positionen
    /// steuerbefreit und tragen den Satz null.
    /// </param>
    /// <param name="signed">
    /// Dürfen Mengen und Beträge ein Minus tragen? Nur bei Storno, Korrektur
    /// und Gutschrift.
    /// </param>
    public static PositionDetectionResult Detect(
        IReadOnlyList<PdfTextLine> lines,
        DetectedTotals totals,
        bool smallBusiness = false,
        bool signed = false)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(totals);

        if (lines.Count == 0)
        {
            return PositionDetectionResult.Empty;
        }

        lines = JoinTwoLineHeaders(lines);

        HeaderLayout[] headers =
        [
            .. lines.Select(TryBuildHeader)
                .Where(header => header is not null)
                .Cast<HeaderLayout>()
                .Select(header => header with { IsSigned = signed }),
        ];

        PdfTextLine[] headerLines = [.. headers.Select(candidate => candidate.Line)];

        if (!PositionTablePages.FormOneTable(headerLines))
        {
            return PositionDetectionResult.Rejected(
                headers.Length == 0 ? PositionRejection.NoHeader : PositionRejection.SeveralTables);
        }

        // Zuerst ohne Rabatt und Zuschläge. Geht die Rechnung so auf, sind
        // solche Zeilen nur ein Hinweis – es sei denn, unter ihnen steht keine
        // sichere Summe mehr, die das bestätigt.
        PositionDetectionResult plain = DetectTable(lines, headers, headerLines, totals, null, smallBusiness);
        DocumentAllowanceSection? section = DocumentAllowanceSection.Find(lines, headerLines[0], totals);

        return section is null || (plain.HasPositions && HasHighTotal(section.Totals))
            ? plain
            : DetectTable(
                lines, headers, headerLines, WithDerivedNet(section.Totals), section, smallBusiness);
    }

    /// <summary>Der erste Kopf einer Positionstabelle, falls es einen gibt.</summary>
    public static PdfTextLine? FindHeader(IReadOnlyList<PdfTextLine> lines)
        => JoinTwoLineHeaders(lines).Find(line => TryBuildHeader(line) is not null);

    /// <summary>
    /// Ersetzt zwei Kopfzeilen durch eine, wenn sie zusammen einen bekannten
    /// Tabellenkopf ergeben. Alle anderen Zeilen bleiben, wie sie sind.
    /// </summary>
    private static List<PdfTextLine> JoinTwoLineHeaders(IReadOnlyList<PdfTextLine> lines)
    {
        var joined = new List<PdfTextLine>(lines.Count);

        for (int index = 0; index < lines.Count; index++)
        {
            if (index + 1 < lines.Count && TryJoinHeader(lines[index], lines[index + 1]) is { } header)
            {
                joined.Add(header);
                index++;
                continue;
            }

            joined.Add(lines[index]);
        }

        return joined;
    }

    private static PdfTextLine? TryJoinHeader(PdfTextLine upper, PdfTextLine lower)
    {
        double distance = lower.Top - upper.Top;

        // Ist schon die untere Zeile allein ein Kopf, gehört die obere nicht dazu.
        if (upper.PageNumber != lower.PageNumber
            || distance is <= 0d or > MaximumHeaderRowDistanceInPoints
            || TryBuildHeader(lower) is not null)
        {
            return null;
        }

        // Eine reine Währungszeile liest die Tabelle selbst, und zwar nur einmal.
        if (TryBuildHeader(upper) is { } single && IsCurrencyRow(lower, single, upper.Top))
        {
            return null;
        }

        return TwoLineHeader.Join(upper, lower, MaximumWordGapInPoints) is { } joined
               && TryBuildHeader(joined) is not null
            ? joined
            : null;
    }

    /// <summary>
    /// Manche Rechnungen nennen nach Rabatt oder Versand gleich die Steuer.
    /// Der Nettobetrag ist dann der Gesamtbetrag ohne Steuer; bestätigen muss
    /// ihn die Rechenprobe wie jeden gelesenen.
    /// </summary>
    private static DetectedTotals WithDerivedNet(DetectedTotals totals)
        => totals.Net is null && IsHigh(totals.Tax) && IsHigh(totals.Gross)
            ? totals with { Net = totals.Gross! with { Value = totals.Gross.Value - totals.Tax!.Value } }
            : totals;

    private static bool HasHighTotal(DetectedTotals totals)
        => IsHigh(totals.Net) || IsHigh(totals.Tax) || IsHigh(totals.Gross) || IsHigh(totals.Payable);

    /// <summary>
    /// Liest die Tabelle einmal. Mit <paramref name="section"/> gehören Rabatt
    /// und Zuschläge auf die ganze Rechnung zur Rechenprobe, die dann auf den
    /// Cent aufgehen muss.
    /// </summary>
    private static PositionDetectionResult DetectTable(
        IReadOnlyList<PdfTextLine> lines,
        HeaderLayout[] headers,
        PdfTextLine[] headerLines,
        DetectedTotals totals,
        DocumentAllowanceSection? section,
        bool smallBusiness)
    {
        HeaderLayout header = headers[0];
        decimal? documentVatRate = smallBusiness ? 0m : ResolveDocumentVatRate(header, totals);

        if (!header.Has(ColumnRole.Vat) && documentVatRate is null)
        {
            return PositionDetectionResult.Rejected(PositionRejection.VatRateUnclear);
        }

        PdfTextLine[] following = PositionTablePages.Body(lines, headerLines);
        var detected = new List<DetectedInvoiceLine>();
        var numbers = new HashSet<int>();
        var group = new PositionGroup();
        int boundaryIndex = -1;
        bool endsWithSubtotal = false;
        double lastConsumedTop = header.Line.Top;
        PdfTextLine currentHeader = header.Line;
        bool startsPage = false;

        for (int index = 0; index < following.Length; index++)
        {
            PdfTextLine line = following[index];

            if (headerLines.Contains(line))
            {
                // Ein Übertrag kann auch über dem wiederholten Kopf stehen.
                if (LinesAbove(line).Any(above => PositionGroup.IsCarry(above.Text)
                                                  && !group.IsRunningTotal(above.Text)))
                {
                    return PositionDetectionResult.Rejected(PositionRejection.CarryMismatch);
                }

                currentHeader = line;
                lastConsumedTop = line.Top;
                startsPage = true;
                continue;
            }

            // Nur unmittelbar unter dem Kopf und nur einmal: Die Währungszeile
            // gehört zur Beschriftung, nicht zum Tabellenkörper.
            if ((index == 0 || following[index - 1] == currentHeader)
                && IsCurrencyRow(line, header, currentHeader.Top))
            {
                continue;
            }

            bool isBoundary = IsEndBoundary(line.Text, header.IsSigned)
                || (section?.StartsWith(line, detected.Sum(NetAmount)) == true && !TableContinuesAfter(index));
            bool isSubtotal = group.TryClose(line.Text) || group.IsRunningTotal(line.Text);

            // „Zwischensumme“ beendet eine Gruppe oder die ganze Tabelle. Den
            // Unterschied macht, ob die Tabelle danach noch weitergeht.
            if (isSubtotal
                && (!isBoundary || TableContinuesAfter(index))
                && !PositionGroup.IsCarry(line.Text))
            {
                continue;
            }

            if (isBoundary)
            {
                boundaryIndex = index;
                endsWithSubtotal = isSubtotal;
                break;
            }

            if (TryReadPrimaryLine(
                    line, header, documentVatRate, detected.Count + 1,
                    out DetectedInvoiceLine item))
            {
                // Auf der neuen Seite muss die Zählung weitergehen. Eine Lücke
                // hieße, dass am Seitenende eine Position fehlt.
                if (!numbers.Add(item.Number)
                    || (startsPage && detected.Count > 0 && item.Number != NextNumber(detected)))
                {
                    return PositionDetectionResult.Rejected(PositionRejection.NumberingBroken);
                }

                startsPage = false;

                detected.Add(item);
                group.Add(NetAmount(item));
                lastConsumedTop = line.Top;
                continue;
            }

            if (PositionGroup.IsCarry(line.Text))
            {
                if (!group.IsRunningTotal(line.Text))
                {
                    return PositionDetectionResult.Rejected(PositionRejection.CarryMismatch);
                }

                if (TableContinuesAfter(index))
                {
                    continue;
                }

                // Alle Positionen sind gelesen, nur die Summen stehen auf der
                // nächsten Seite.
                boundaryIndex = index;
                break;
            }

            if (startsPage && group.RepeatsHeading(line.Text))
            {
                continue;
            }

            if (HasPrimaryLine(following.Skip(index + 1).Take(1)) && group.TryOpen(line.Text))
            {
                continue;
            }

            if (group.HasPositions
                && !(smallBusiness && SmallBusinessNoteDetector.IsNote(line.Text))
                && TryReadDescriptionContinuation(
                    line, header, lastConsumedTop, out string continuation))
            {
                DetectedInvoiceLine previous = detected[^1];
                string description = string.IsNullOrWhiteSpace(previous.Description)
                    ? continuation
                    : previous.Description + " " + continuation;

                detected[^1] = previous with
                {
                    Description = description,
                    Evidence = [.. previous.Evidence, line.Text],
                };
                lastConsumedTop = line.Top;
                continue;
            }

            // Unter dem Tabellenteil einer Seite dürfen Hinweise stehen, wenn
            // die Tabelle weitergeht und keine der Zeilen einen Betrag nennt.
            int nextHeader = Array.FindIndex(following, index, headerLines.Contains);

            if (detected.Count > 0
                && nextHeader >= 0
                && !following[index..nextHeader].Any(PositionTablePages.HasAmount))
            {
                index = nextHeader - 1;
                continue;
            }

            // Zwischen Kopf und Summengrenze wird keine inhaltliche Zeile
            // übersprungen. Was weder Position noch Fortsetzung ist, macht
            // die scheinbar vollständige Tabelle unzuverlässig.
            return PositionDetectionResult.Rejected(PositionRejection.LineNotUnderstood);
        }

        if (detected.Count == 0 || boundaryIndex < 0 || group.IsOpen)
        {
            return PositionDetectionResult.Rejected(PositionRejection.EndNotFound);
        }

        // Eine Zwischensumme darf keine späteren Positionen verstecken. Auch
        // ein zweiter Tabellenkörper wird so verworfen, mit und ohne Kopf.
        if (TableContinuesAfter(boundaryIndex))
        {
            return PositionDetectionResult.Rejected(PositionRejection.PositionsAfterEnd);
        }

        // Andere Seiten dürfen Begleittext enthalten, aber keinen zweiten
        // Tabellenkörper ohne eigenen Kopf. Geprüft wird ausschließlich mit
        // derselben Spaltengeometrie und derselben vollständigen Zeilenlogik;
        // ein beliebiger Text in der Beschreibungsspalte ist kein Verdacht.
        if (HasPrimaryLine(lines.Where(line => headerLines.All(h => h.PageNumber != line.PageNumber)))
            || headerLines.Skip(1).Any(repeated => HasPrimaryLine(LinesAbove(repeated))))
        {
            return PositionDetectionResult.Rejected(PositionRejection.PositionsAfterEnd);
        }

        IReadOnlyList<DetectedAllowanceCharge>? allowancesAndCharges = section is null
            ? []
            : section.Reconcile(
                following[boundaryIndex], endsWithSubtotal, detected, detected.Sum(NetAmount));

        if (allowancesAndCharges is null)
        {
            return PositionDetectionResult.Rejected(PositionRejection.AllowanceMismatch);
        }

        if (!PassesDocumentTotalsGate(
                detected, allowancesAndCharges, totals, smallBusiness,
                section is null ? DocumentTotalTolerance : 0m))
        {
            return PositionDetectionResult.Rejected(PositionRejection.TotalsMismatch);
        }

        return new PositionDetectionResult
        {
            Lines = detected,
            PageNumber = header.Line.PageNumber,
            HeaderText = header.Line.Text,
            AllowancesAndCharges = allowancesAndCharges,
            Totals = section?.Totals,
        };

        bool HasPrimaryLine(IEnumerable<PdfTextLine> candidates)
            => candidates.Any(line => TryReadPrimaryLine(
                line, header, documentVatRate, detected.Count + 1, out _));

        bool TableContinuesAfter(int index)
            => following.Skip(index + 1).Any(headerLines.Contains)
               || HasPrimaryLine(following.Skip(index + 1));

        IEnumerable<PdfTextLine> LinesAbove(PdfTextLine repeated)
            => lines.Where(line => line.PageNumber == repeated.PageNumber && line.Top < repeated.Top);
    }

    /// <summary>Die nächste Nummer in derselben Schrittweite, etwa 3 nach 1, 2 oder 30 nach 10, 20.</summary>
    private static int NextNumber(List<DetectedInvoiceLine> detected)
        => (2 * detected[^1].Number) - (detected.Count > 1 ? detected[^2].Number : 0);

    private static decimal NetAmount(DetectedInvoiceLine line)
        => Amounts.Round((line.Quantity * line.NetUnitPrice) - line.AllowanceAmount);

    private static HeaderLayout? TryBuildHeader(PdfTextLine line)
    {
        PdfTextToken[] tokens = [.. line.Tokens.OrderBy(token => token.Left)];

        if (tokens.Length == 0
            || tokens.Any(token => token.Right <= token.Left))
        {
            return null;
        }

        string[] normalized = [.. tokens.Select(token => NormalizeHeaderToken(token.Text))];

        if (UnsupportedHeaderAliases.Any(alias => ContainsSequence(normalized, alias)))
        {
            return null;
        }

        HeaderSpan[] candidates =
        [
            .. Enum.GetValues<ColumnRole>()
                .SelectMany(role => FindHeaderMatches(role, tokens, normalized)),
        ];

        var selected = new List<HeaderSpan>();

        foreach (ColumnRole role in Enum.GetValues<ColumnRole>())
        {
            HeaderSpan[] matches =
            [
                .. candidates.Where(match => match.Role == role && !IsShadowed(match, candidates)),
            ];

            if (matches.Length == 0)
            {
                continue;
            }

            int longest = matches.Max(match => match.EndIndex - match.StartIndex);
            HeaderSpan[] longestMatches =
            [
                .. matches.Where(match => match.EndIndex - match.StartIndex == longest)
                    .DistinctBy(match => (match.StartIndex, match.EndIndex)),
            ];

            if (longestMatches.Length != 1)
            {
                return null;
            }

            selected.Add(longestMatches[0]);
        }

        // Die Einheitsspalte ist ausdrücklich **nicht** dabei. Sehr viele
        // Rechnungen führen keine; die Menge steht dort ohne Einheit. Das ist
        // eine Lücke im Dokument und kein unsicherer Aufbau – die Tabelle
        // deswegen zu verwerfen hieß, eine sichere Aussage wegzuwerfen.
        ColumnRole[] mandatory =
        [ColumnRole.Description, ColumnRole.Quantity, ColumnRole.UnitPrice];

        if (mandatory.Any(role => selected.Count(span => span.Role == role) != 1))
        {
            return null;
        }

        if (selected.SelectMany(span => Enumerable.Range(
                span.StartIndex, span.EndIndex - span.StartIndex + 1))
            .GroupBy(index => index)
            .Any(group => group.Count() != 1))
        {
            return null;
        }

        var covered = selected.SelectMany(span => Enumerable.Range(
            span.StartIndex, span.EndIndex - span.StartIndex + 1)).ToHashSet();

        if (covered.Count != tokens.Length)
        {
            return null;
        }

        HeaderSpan[] ordered = [.. selected.OrderBy(span => span.Left)];

        if (ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.Right >= pair.Second.Left)
            || !HasSupportedOrder(ordered))
        {
            return null;
        }

        bool countsHours = ordered.Any(span => span.Role == ColumnRole.Quantity
                                               && span.NormalizedText == HourColumnLabel);

        // „Stunden“ nennt die Einheit bereits. Eine zweite Angabe daneben
        // wäre ein Widerspruch, den hier niemand auflösen kann.
        if (countsHours && ordered.Any(span => span.Role == ColumnRole.Unit))
        {
            return null;
        }

        HeaderSpan unitPrice = ordered.Single(span => span.Role == ColumnRole.UnitPrice);

        if (unitPrice.NormalizedText == "preis"
            && ordered.All(span => span.Role != ColumnRole.LineTotal))
        {
            return null;
        }

        var columns = new List<HeaderColumn>(ordered.Length);

        for (int index = 0; index < ordered.Length; index++)
        {
            double minimum = index == 0
                ? double.NegativeInfinity
                : Midpoint(ordered[index - 1].Right, ordered[index].Left);
            double maximum = index == ordered.Length - 1
                ? double.PositiveInfinity
                : Midpoint(ordered[index].Right, ordered[index + 1].Left);

            double textLimit = index == ordered.Length - 1
                ? double.PositiveInfinity
                : ordered[index + 1].Left;

            columns.Add(new HeaderColumn(ordered[index].Role, minimum, maximum, textLimit));
        }

        string allowance = ordered.Where(span => span.Role == ColumnRole.Allowance)
            .Select(span => string.Concat(normalized[span.StartIndex..(span.EndIndex + 1)]))
            .FirstOrDefault(string.Empty);

        return new HeaderLayout(line, columns, countsHours ? HourUnitCode : null)
        {
            AllowanceSign = allowance.EndsWith('%') ? "%"
                : allowance.EndsWith('€') || allowance.EndsWith("eur", StringComparison.Ordinal) ? "€"
                : string.Empty,
        };
    }

    /// <summary>
    /// Die längere, genauere Beschriftung schlägt die kürzere.
    ///
    /// **Warum das nötig ist:** Mehrere Familien teilen sich ein Wort.
    /// <c>Netto Einzelpreis</c> enthält <c>Netto</c>, <c>USt in €</c> enthält
    /// <c>USt</c>. Ohne diese Regel meldeten zwei Rollen einen Anspruch auf
    /// dieselben Tokens, und der Kopf gälte als mehrdeutig – obwohl er für
    /// einen Menschen völlig eindeutig ist.
    ///
    /// Verdrängt wird nur, was **vollständig** in einer echt längeren
    /// Beschriftung einer **anderen** Rolle steckt. Zwei gleich lange
    /// Ansprüche bleiben beide stehen und führen weiterhin dazu, dass der Kopf
    /// verworfen wird. Das ist die Absicht: Echte Mehrdeutigkeit soll auffallen.
    /// </summary>
    private static bool IsShadowed(HeaderSpan span, IReadOnlyList<HeaderSpan> candidates)
        => candidates.Any(other
            => other.Role != span.Role
               && other.StartIndex <= span.StartIndex
               && other.EndIndex >= span.EndIndex
               && other.EndIndex - other.StartIndex > span.EndIndex - span.StartIndex);

    private static HeaderSpan[] FindHeaderMatches(
        ColumnRole role,
        PdfTextToken[] tokens,
        string[] normalized)
    {
        var matches = new List<HeaderSpan>();

        foreach (HeaderAlias alias in HeaderAliases.Where(alias => alias.Role == role))
        {
            for (int start = 0; start <= normalized.Length - alias.Tokens.Length; start++)
            {
                if (!alias.Tokens.Select((value, offset) => normalized[start + offset] == value).All(v => v))
                {
                    continue;
                }

                int end = start + alias.Tokens.Length - 1;

                if (Enumerable.Range(start + 1, end - start)
                    .Any(index => index - start >= alias.CloseFrom
                                  && tokens[index].Left - tokens[index - 1].Right > MaximumWordGapInPoints))
                {
                    continue;
                }

                matches.Add(new HeaderSpan(
                    role, start, end, tokens[start].Left, tokens[end].Right, alias.Label));
            }
        }

        // Bei „MwSt %“ ist das Prozentzeichen nur Teil derselben Beschriftung,
        // kein zweiter plausibler VAT-Bereich.
        if (role == ColumnRole.Vat
            && matches.Any(match => match.NormalizedText != "%"))
        {
            matches.RemoveAll(match => match.NormalizedText == "%");
        }

        // In „EP ... Gesamt Preis“ bezeichnet das zweite Wort nicht noch
        // einmal den Einzelpreis. Ein vorhandener spezifischer Preisheader
        // schlägt deshalb den bloßen Resttoken „Preis“.
        if (role == ColumnRole.UnitPrice
            && matches.Any(match => match.NormalizedText != "preis"))
        {
            matches.RemoveAll(match => match.NormalizedText == "preis");
        }

        return [.. matches];
    }

    private static bool HasSupportedOrder(IReadOnlyList<HeaderSpan> columns)
    {
        int description = IndexOf(columns, ColumnRole.Description);
        int quantity = IndexOf(columns, ColumnRole.Quantity);
        int price = IndexOf(columns, ColumnRole.UnitPrice);

        // Beschreibung und Menge stehen links vom Preis – in dieser oder, wie
        // bei „Pos | Menge | Text“, in umgekehrter Reihenfolge.
        if (description > price || quantity > price)
        {
            return false;
        }

        bool quantityFirst = quantity < description;

        // Wenn es eine Einheitsspalte gibt, folgt sie auf die Menge und steht
        // noch vor der nächsten Pflichtspalte. Fehlt sie, entfällt die
        // Bedingung – nicht die Prüfung.
        if (columns.Any(column => column.Role == ColumnRole.Unit))
        {
            int unit = IndexOf(columns, ColumnRole.Unit);

            if (!(quantity < unit && unit < (quantityFirst ? description : price)))
            {
                return false;
            }
        }

        if (columns.Any(column => column.Role == ColumnRole.Position)
            && IndexOf(columns, ColumnRole.Position) > Math.Min(description, quantity))
        {
            return false;
        }

        if (columns.Any(column => column.Role == ColumnRole.ArticleNumber))
        {
            int article = IndexOf(columns, ColumnRole.ArticleNumber);

            // Vor allem anderen – oder unmittelbar vor der Bezeichnung, wenn
            // Menge und Einheit bereits davor stehen.
            if (article > Math.Min(description, quantity)
                && !(quantityFirst && article == description - 1))
            {
                return false;
            }
        }

        // Der Rabatt steht zwischen Einzelpreis und Gesamtpreis. Dahinter wäre
        // offen, ob er schon abgezogen ist.
        if (columns.Any(column => column.Role == ColumnRole.Allowance)
            && (IndexOf(columns, ColumnRole.Allowance) < price
                || (columns.Any(column => column.Role == ColumnRole.LineTotal)
                    && IndexOf(columns, ColumnRole.Allowance) > IndexOf(columns, ColumnRole.LineTotal))))
        {
            return false;
        }

        // Alle Ergebnisspalten stehen rechts vom Einzelpreis. Eine Summe
        // links davon wäre kein bekannter Rechnungsaufbau.
        return columns
            .Where(column => column.Role is ColumnRole.LineTotal or ColumnRole.Vat
                             or ColumnRole.LineVatAmount or ColumnRole.LineGrossTotal)
            .All(column => IndexOf(columns, column.Role) > price);
    }

    /// <summary>
    /// Erkennt die zweite Kopfzeile, die unter den Betragsspalten nur noch
    /// einmal die Währung nennt.
    ///
    /// Zugelassen ist ausschließlich der Euro, und zwar allein in
    /// Betragsspalten. Jeder andere Inhalt – eine fremde Währung, ein Zusatz
    /// wie „brutto“, ein Wort unter der Menge – wäre eine Aussage über die
    /// Tabelle, die hier niemand auswertet. Die Zeile gilt dann als nicht
    /// verstanden, und die Tabelle fällt.
    /// </summary>
    private static bool IsCurrencyRow(PdfTextLine line, HeaderLayout header, double headerTop)
        => line.Top - headerTop <= MaximumCurrencyRowDistanceInPoints
           && TryAssignCells(line, header, out IReadOnlyDictionary<ColumnRole, string> cells)
           && cells.Any(cell => cell.Value.Length > 0)
           && cells.Where(cell => cell.Value.Length > 0)
               .All(cell => cell.Value is "EUR" or "€"
                            && cell.Key is ColumnRole.UnitPrice or ColumnRole.LineTotal
                                or ColumnRole.LineVatAmount or ColumnRole.LineGrossTotal);

    private static bool TryReadPrimaryLine(
        PdfTextLine line,
        HeaderLayout header,
        decimal? documentVatRate,
        int fallbackNumber,
        out DetectedInvoiceLine detected)
    {
        detected = null!;

        if (!TryAssignCells(line, header, out IReadOnlyDictionary<ColumnRole, string> cells))
        {
            return false;
        }

        string name = Cell(cells, ColumnRole.Description);
        string quantityText = Cell(cells, ColumnRole.Quantity);
        string priceText = Cell(cells, ColumnRole.UnitPrice);

        if (name.Length == 0 || quantityText.Length == 0 || priceText.Length == 0
            || !TryParseMoneyCell(priceText, PriceCell(), out decimal unitPrice)
            || unitPrice < 0m)
        {
            return false;
        }

        bool isNegative = false;

        if (header.IsSigned)
        {
            quantityText = DetectionParsers.WithoutMinus(quantityText, out isNegative);
        }

        if (!TryReadQuantityAndUnit(
                cells, header, quantityText, out decimal quantity, out string? unitCode))
        {
            return false;
        }

        quantity = isNegative ? -quantity : quantity;

        int number = fallbackNumber;

        if (header.Has(ColumnRole.Position)
            && (!int.TryParse(Cell(cells, ColumnRole.Position), NumberStyles.None,
                              CultureInfo.InvariantCulture, out number)
                || number <= 0))
        {
            return false;
        }

        decimal vatRate;

        if (documentVatRate == 0m)
        {
            // Nur bei § 19 UStG: Eine Steuerspalte darf leer sein oder null
            // nennen. Alles andere widerspricht dem Hinweis.
            if (!EmptyOrZeroRate().IsMatch(Cell(cells, ColumnRole.Vat)))
            {
                return false;
            }

            vatRate = 0m;
        }
        else if (header.Has(ColumnRole.Vat))
        {
            if (!TryParseVatRate(Cell(cells, ColumnRole.Vat), out vatRate))
            {
                return false;
            }
        }
        else if (documentVatRate is { } rate)
        {
            vatRate = rate;
        }
        else
        {
            return false;
        }

        decimal gross = quantity * unitPrice;
        decimal? explicitTotal = null;

        if (header.Has(ColumnRole.LineTotal))
        {
            if (!TryParseMoneyCell(Cell(cells, ColumnRole.LineTotal), header.IsSigned, out decimal parsedTotal))
            {
                return false;
            }

            explicitTotal = parsedTotal;
        }

        if (!TryReadAllowance(
                Cell(cells, ColumnRole.Allowance), header.AllowanceSign, gross, explicitTotal,
                out decimal allowance))
        {
            return false;
        }

        decimal lineNet = Amounts.Round(gross - allowance);

        if (explicitTotal is { } total && total != lineNet)
        {
            return false;
        }

        if (!PassesLineEvidence(cells, header, lineNet, vatRate))
        {
            return false;
        }

        detected = new DetectedInvoiceLine(
            number,
            name,
            null,
            quantity,
            unitCode,
            unitPrice,
            explicitTotal,
            documentVatRate == 0m ? VatCategory.Exempt : VatCategory.StandardRate,
            vatRate,
            [header.Line.Text, line.Text],
            allowance);

        return true;
    }

    /// <summary>
    /// Rechnet den Rabatt einer Position in einen Betrag um.
    ///
    /// Ob Prozent oder Euro gemeint sind, sagt das Zeichen in der Zelle oder
    /// im Kopf. Fehlt es, entscheidet der gedruckte Zeilenbetrag. Ohne ihn
    /// bliebe nur Raten, und die Tabelle fällt.
    /// </summary>
    private static bool TryReadAllowance(
        string text, string headerSign, decimal gross, decimal? total, out decimal allowance)
    {
        allowance = 0m;
        Match match = AllowanceCell().Match(text.Trim());

        if (!match.Success)
        {
            return false;
        }

        if (!match.Groups["wert"].Success)
        {
            return true;
        }

        string cellSign = match.Groups["zeichen"].Value switch
        {
            "" => string.Empty,
            "%" => "%",
            _ => "€",
        };

        if (!DetectionParsers.TryParseGermanDecimal(match.Groups["wert"].Value, out decimal value)
            || (cellSign.Length > 0 && headerSign.Length > 0 && cellSign != headerSign))
        {
            return false;
        }

        string sign = cellSign.Length > 0 ? cellSign : headerSign;

        if (value == 0m)
        {
            return true;
        }

        if (sign.Length == 0 && total is null)
        {
            return false;
        }

        var candidates = new List<decimal>();

        if (sign != "%")
        {
            candidates.Add(Amounts.Round(value));
        }

        // Manche Programme runden den Rabatt, andere den Zeilenbetrag.
        if (sign != "€")
        {
            candidates.Add(Amounts.Round(gross * value / 100m));
            candidates.Add(Amounts.Round(gross) - Amounts.Round(gross * (100m - value) / 100m));
        }

        // Bei negativer Menge mindert der Rabatt die Erstattung. Gerechnet wird
        // ohne Vorzeichen, der Betrag trägt danach das der Zeile.
        int direction = gross < 0m ? -1 : 1;
        decimal? found = candidates
            .Select(candidate => (decimal?)Math.Abs(candidate))
            .FirstOrDefault(candidate
                => candidate <= direction * gross
                   && (total is null || Amounts.Round(gross - (direction * candidate.Value)) == total));

        allowance = direction * (found ?? 0m);

        return found is not null;
    }

    /// <summary>
    /// Prüft die ausgeschriebenen Kontrollbeträge einer Position.
    ///
    /// **Diese Spalten werden geprüft und danach verworfen.** Sie wandern
    /// nicht in <see cref="DetectedInvoiceLine"/> und werden nie zu einem
    /// zweiten Rechnungsfeld – die fertige Rechnung entsteht weiterhin
    /// ausschließlich aus Menge, Einzelpreis und Steuersatz über den
    /// bestehenden Rechner.
    ///
    /// Ihr Wert liegt in der Gegenprobe: Eine Tabelle, deren eigene Beträge
    /// nicht zu ihren eigenen Mengen passen, ist nicht verstanden. Eine
    /// einzige Abweichung verwirft sie vollständig.
    ///
    /// Gerundet wird mit <see cref="Amounts.Round"/> – denselben Regeln wie in
    /// der Rechnung. Eine eigene Rundungsdefinition an dieser Stelle wäre der
    /// Anfang zweier Wahrheiten.
    /// </summary>
    private static bool PassesLineEvidence(
        IReadOnlyDictionary<ColumnRole, string> cells,
        HeaderLayout header,
        decimal lineNet,
        decimal vatRate)
    {
        decimal lineVat = Amounts.Round(lineNet * vatRate / 100m);

        if (header.Has(ColumnRole.LineVatAmount)
            && (!TryParseMoneyCell(Cell(cells, ColumnRole.LineVatAmount), header.IsSigned, out decimal parsedVat)
                || parsedVat != lineVat))
        {
            return false;
        }

        if (header.Has(ColumnRole.LineGrossTotal)
            && (!TryParseMoneyCell(Cell(cells, ColumnRole.LineGrossTotal), header.IsSigned, out decimal parsedGross)
                || parsedGross != lineNet + lineVat))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Liest Menge und Mengeneinheit einer Zeile.
    ///
    /// Die Einheit kann auf drei Wegen im Dokument stehen: in einer eigenen
    /// Spalte, unmittelbar hinter der Menge (<c>4,00 HUR</c>) oder gar nicht.
    /// Der Rückgabewert unterscheidet ausdrücklich zwischen „nicht angegeben“
    /// (<see langword="null"/>) und „angegeben, aber nicht verstanden“
    /// (<see langword="false"/>, also Tabelle verwerfen).
    ///
    /// Die zusammengesetzte Schreibweise wird **nur** ausgewertet, wenn es
    /// keine Einheitsspalte gibt. Gibt es eine, ist die Menge eine Menge; ein
    /// Wortanhang wäre dort ein unerwarteter Aufbau und kein Fund.
    /// </summary>
    private static bool TryReadQuantityAndUnit(
        IReadOnlyDictionary<ColumnRole, string> cells,
        HeaderLayout header,
        string quantityText,
        out decimal quantity,
        out string? unitCode)
    {
        quantity = 0m;
        unitCode = null;

        if (header.Has(ColumnRole.Unit))
        {
            string unitText = Cell(cells, ColumnRole.Unit);

            if (unitText.Length == 0 || !TryMapUnit(unitText, out string mapped))
            {
                return false;
            }

            unitCode = mapped;

            return TryParseQuantity(quantityText, out quantity) && quantity > 0m;
        }

        if (TryParseQuantity(quantityText, out quantity))
        {
            // Nur eine Zahl: Die Rechnung nennt keine Mengeneinheit – es sei
            // denn, die Spalte selbst heißt schon „Stunden“.
            unitCode = header.QuantityUnitCode;

            return quantity > 0m;
        }

        Match combined = QuantityWithUnit().Match(quantityText.Trim());

        if (!combined.Success
            || !TryParseQuantity(combined.Groups["menge"].Value, out quantity)
            || quantity <= 0m)
        {
            return false;
        }

        // Hier steht eine Einheit. Verstehen wir sie nicht, ist das kein
        // Grund, sie für nicht vorhanden zu erklären – die Tabelle fällt.
        if (!TryMapUnit(combined.Groups["einheit"].Value, out string suffix))
        {
            return false;
        }

        if (header.QuantityUnitCode is { } expected && expected != suffix)
        {
            return false;
        }

        unitCode = suffix;

        return true;
    }

    private static bool TryReadDescriptionContinuation(
        PdfTextLine line,
        HeaderLayout header,
        double previousTop,
        out string continuation)
    {
        continuation = string.Empty;

        double distance = line.Top - previousTop;

        if (distance <= 0d
            || distance > MaximumDescriptionContinuationDistanceInPoints
            || DescriptionExclusions.Any(marker =>
                line.Text.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!TryAssignCells(line, header, out IReadOnlyDictionary<ColumnRole, string> cells))
        {
            return false;
        }

        string description = Cell(cells, ColumnRole.Description);

        if (description.Length == 0
            || cells.Any(cell => cell.Key != ColumnRole.Description
                                 && cell.Value.Length > 0))
        {
            return false;
        }

        continuation = description;
        return true;
    }

    private static bool TryAssignCells(
        PdfTextLine line,
        HeaderLayout header,
        out IReadOnlyDictionary<ColumnRole, string> cells)
    {
        var assigned = header.Columns.ToDictionary(column => column.Role, _ => new List<PdfTextToken>());

        HeaderColumn description = header.Columns.Single(column => column.Role == ColumnRole.Description);

        foreach (PdfTextToken token in line.Tokens.OrderBy(token => token.Left))
        {
            // Ein langer Text endet nicht an der Mitte zur nächsten Spalte.
            // Schließt ein Wort lückenlos an die Bezeichnung an und bleibt vor
            // der nächsten Beschriftung, gehört es noch dazu.
            if (assigned[ColumnRole.Description] is [.., PdfTextToken previous]
                && token.Left - previous.Right <= MaximumWordGapInPoints
                && token.Right < description.TextLimit)
            {
                assigned[ColumnRole.Description].Add(token);
                continue;
            }

            HeaderColumn[] matching =
            [
                .. header.Columns.Where(column => token.Left >= column.Minimum
                                                   && token.Right <= column.Maximum),
            ];

            if (matching.Length != 1)
            {
                cells = null!;
                return false;
            }

            assigned[matching[0].Role].Add(token);
        }

        cells = assigned.ToDictionary(
            pair => pair.Key,
            pair => string.Join(" ", pair.Value.Select(token => token.Text)).Trim());
        return true;
    }

    /// <summary>
    /// Der Steuersatz für Tabellen ohne eigene Steuerspalte.
    ///
    /// Es gibt genau zwei Wege, und beide verlangen **einen einzigen**
    /// Dokumentsteuersatz von 7 oder 19 Prozent:
    ///
    /// * ein zweifelsfrei gelesener Satz, oder
    /// * ein unsicher gelesener Satz, den die Dokumentsummen bestätigen.
    ///
    /// **Warum der zweite Weg nötig ist:** Der <c>TotalsDetector</c> vergibt
    /// für Steuersätze nie die Stufe <c>High</c> – ein Prozentwert in einer
    /// Zeile mit Steuerbezug ist für sich genommen eben nicht zweifelsfrei.
    /// Ohne diesen Weg wäre der Rückfall unerreichbar und jede Rechnung ohne
    /// Steuerspalte ergäbe null Positionen.
    ///
    /// **Warum das nichts lockert:** Ein unsicherer Satz genügt nach wie vor
    /// nicht. Er wird nur verwendet, wenn er sich aus den sicher gelesenen
    /// Dokumentsummen nachrechnen lässt. Danach greift unverändert
    /// <see cref="PassesDocumentTotalsGate"/> und misst die erkannten
    /// Positionen an denselben Summen. Beides zusammen ergibt eine
    /// zweistufige Beweiskette – und nicht ein „Medium reicht jetzt“.
    /// </summary>
    private static decimal? ResolveDocumentVatRate(
        HeaderLayout header,
        DetectedTotals totals)
    {
        if (header.Has(ColumnRole.Vat) || totals.VatRates.Count != 1)
        {
            return null;
        }

        DetectedValue<decimal> rate = totals.VatRates[0];

        if (rate.Value is not (7m or 19m))
        {
            return null;
        }

        return rate.Confidence switch
        {
            DetectionConfidence.High => rate.Value,
            DetectionConfidence.Medium when IsConfirmedByTotals(rate.Value, totals) => rate.Value,
            _ => null,
        };
    }

    /// <summary>
    /// Rechnet einen unsicher gelesenen Steuersatz gegen die Dokumentsummen
    /// nach.
    ///
    /// Alle drei Summen müssen zweifelsfrei gelesen sein – eine Bestätigung
    /// ist nur so viel wert wie die Zahlen, die sie tragen. Gerundet und
    /// verglichen wird mit den vorhandenen Mitteln: <see cref="Amounts.Round"/>
    /// und <see cref="DocumentTotalTolerance"/>. Eine eigene Rundungs- oder
    /// Toleranzdefinition an dieser Stelle wäre der Anfang zweier Wahrheiten.
    /// </summary>
    private static bool IsConfirmedByTotals(decimal rate, DetectedTotals totals)
    {
        if (!IsHigh(totals.Net) || !IsHigh(totals.Tax) || !IsHigh(totals.Gross))
        {
            return false;
        }

        decimal net = totals.Net!.Value;
        decimal tax = totals.Tax!.Value;
        decimal gross = totals.Gross!.Value;

        return Math.Abs(tax - Amounts.Round(net * rate / 100m)) <= DocumentTotalTolerance
               && Math.Abs(gross - (net + tax)) <= DocumentTotalTolerance;
    }

    /// <summary>
    /// Misst die Positionen an den sicher erkannten Dokumentsummen.
    ///
    /// Ohne Umsatzsteuer sind Netto, Brutto und Zahlbetrag gleich. Nur dann
    /// genügt einer davon als Maßstab; passen müssen immer alle erkannten.
    /// </summary>
    private static bool PassesDocumentTotalsGate(
        List<DetectedInvoiceLine> detected,
        IReadOnlyList<DetectedAllowanceCharge> allowancesAndCharges,
        DetectedTotals document,
        bool smallBusiness,
        decimal tolerance)
    {
        var lines = new List<InvoiceLine>(detected.Count);

        foreach (DetectedInvoiceLine item in detected)
        {
            // Für die reine Rechenprobe ist die Mengeneinheit bedeutungslos –
            // gerechnet wird über Menge und Einzelpreis. Nennt die Rechnung
            // keine Einheit, steht hier deshalb ein Platzhalter, der diese
            // Methode nie verlässt. Er wird nirgends gespeichert, nirgends
            // angezeigt und wandert nicht in den Entwurf; dort bleibt die
            // Einheit ausdrücklich leer.
            UnitCode unit = UnitCode.Piece;

            if (item.UnitCode is { } code && !UnitCode.TryParse(code, out unit))
            {
                return false;
            }

            lines.Add(new InvoiceLine(
                item.Number, item.Name, item.Quantity, unit, item.NetUnitPrice,
                item.VatCategory, item.VatRate, item.Description,
                AllowanceAmount: item.AllowanceAmount));
        }

        InvoiceTotals calculated = InvoiceCalculator.Calculate(
            lines,
            [.. allowancesAndCharges.Select(item => new DocumentAllowanceCharge(
                item.IsCharge, item.Amount, item.Reason, item.VatCategory, item.VatRate))],
            0m, 0m);
        bool hasHighNet = IsHigh(document.Net);
        bool hasHighTaxAndGross = IsHigh(document.Tax) && IsHigh(document.Gross);

        bool hasAnyHighTotal = hasHighNet || IsHigh(document.Gross) || IsHigh(document.Payable);

        if (!hasHighNet && !hasHighTaxAndGross && !(smallBusiness && hasAnyHighTotal))
        {
            return false;
        }

        return MatchesIfHigh(document.Net, calculated.TaxBasisTotal, tolerance)
               && MatchesIfHigh(document.Tax, calculated.TaxTotal, tolerance)
               && MatchesIfHigh(document.Gross, calculated.GrandTotal, tolerance)
               && MatchesIfHigh(document.Payable, calculated.DuePayableAmount, tolerance);
    }

    private static bool IsHigh(DetectedValue<decimal>? value)
        => value?.Confidence == DetectionConfidence.High;

    private static bool MatchesIfHigh(
        DetectedValue<decimal>? value, decimal calculated, decimal tolerance)
        => !IsHigh(value) || Math.Abs(value!.Value - calculated) <= tolerance;

    private static bool TryMapUnit(string text, out string code)
    {
        string normalized = NormalizeUnit(text);

        if (UnitMappings.TryGetValue(normalized, out string? mapped)
            && mapped is not null
            && UnitCodeList.IsSupported(mapped))
        {
            code = mapped;
            return true;
        }

        code = string.Empty;
        return false;
    }

    private static bool TryParseQuantity(string text, out decimal value)
    {
        value = 0m;

        return GermanQuantity().IsMatch(text.Trim())
               && DetectionParsers.TryParseGermanDecimal(text, out value);
    }

    private static bool TryParseMoneyCell(string text, bool signed, out decimal value)
    {
        bool isNegative = false;
        string amount = signed ? DetectionParsers.WithoutMinus(text, out isNegative) : text;
        bool success = TryParseMoneyCell(amount, MoneyCell(), out value);
        value = isNegative ? -value : value;

        return success;
    }

    private static bool TryParseMoneyCell(string text, Regex pattern, out decimal value)
    {
        Match match = pattern.Match(text.Trim());

        if (!match.Success)
        {
            value = 0m;
            return false;
        }

        return DetectionParsers.TryParseGermanDecimal(match.Groups["betrag"].Value, out value);
    }

    private static bool TryParseVatRate(string text, out decimal value)
    {
        Match match = VatCell().Match(text.Trim());

        if (!match.Success
            || !DetectionParsers.TryParseGermanDecimal(match.Groups["satz"].Value, out value))
        {
            value = 0m;
            return false;
        }

        return value is 7m or 19m;
    }

    private static bool IsEndBoundary(string text, bool signed)
    {
        string lower = text.ToLowerInvariant();

        return EndMarkers.Any(marker => lower.Contains(marker, StringComparison.Ordinal))
               || TotalsDetector.IsPlainSumLine(text, signed);
    }

    private static string Cell(IReadOnlyDictionary<ColumnRole, string> cells, ColumnRole role)
        => cells.GetValueOrDefault(role, string.Empty);

    /// <summary>
    /// Reduziert einen Kopf-Token auf seinen vergleichbaren Kern.
    ///
    /// Prozent- und Eurozeichen bleiben erhalten. Sie gehören zu
    /// Beschriftungen wie <c>USt in %</c> oder <c>Preis in €</c> und sind dort
    /// bedeutungstragend. Sie allgemein wegzuwerfen wäre bequem und falsch:
    /// Ein weggeworfenes Zeichen macht einen unbekannten Kopf unauffällig, und
    /// unauffällige unbekannte Köpfe sind genau das, was diese Erkennung
    /// verhindern soll.
    ///
    /// Aus demselben Grund bleibt das Zeichen einer fremden Währung stehen:
    /// „Einzelpreis/$“ ist keine Eurospalte.
    /// </summary>
    private static string NormalizeHeaderToken(string text)
    {
        string trimmed = text.Trim().ToLowerInvariant();

        if (trimmed is "%" or "€" or "/")
        {
            return trimmed;
        }

        if (trimmed is "(€)" or "[€]")
        {
            return "€";
        }

        if (trimmed is "(%)" or "[%]")
        {
            return "%";
        }

        return string.Concat(trimmed.Where(character
            => char.IsLetterOrDigit(character)
               || (character != '€'
                   && char.GetUnicodeCategory(character) == UnicodeCategory.CurrencySymbol)));
    }

    /// <summary>
    /// Bringt eine Einheit auf die Schreibweise von <see cref="UnitMappings"/>.
    ///
    /// Entfernt wird nur ein Punkt am Ende. Jedes andere Zeichen bleibt stehen
    /// und führt damit zur Ablehnung: Weggelassen machte es aus „m²“ einmal
    /// „m“, also aus Quadratmetern Meter.
    /// </summary>
    private static string NormalizeUnit(string text)
    {
        string unit = text.Trim().ToLowerInvariant();

        if (unit.EndsWith('.'))
        {
            unit = unit[..^1];
        }

        return unit.Replace('²', '2').Replace('³', '3');
    }

    private static bool ContainsSequence(string[] values, string[] expected)
    {
        for (int start = 0; start <= values.Length - expected.Length; start++)
        {
            if (expected.Select((value, offset) => values[start + offset] == value).All(v => v))
            {
                return true;
            }
        }

        return false;
    }

    private static int IndexOf(IReadOnlyList<HeaderSpan> columns, ColumnRole role)
        => Enumerable.Range(0, columns.Count).Single(index => columns[index].Role == role);

    private static double Midpoint(double left, double right) => left + ((right - left) / 2d);

    private static HeaderAlias Alias(ColumnRole role, params string[] tokens)
        => new(role, tokens, tokens.Length, string.Join("", tokens));

    /// <summary>
    /// Eine Beschriftung, deren Wörter dicht beieinanderstehen müssen, weil
    /// sie sonst zwei Spalten benennen könnten.
    /// </summary>
    private static HeaderAlias CloseAlias(ColumnRole role, params string[] tokens)
        => new(role, tokens, 1, string.Join("", tokens));

    private enum ColumnRole
    {
        Position,
        ArticleNumber,
        Description,
        Quantity,
        Unit,

        /// <summary>
        /// Bekannt, aber fachlich unbeteiligt: Das Lieferdatum je Position
        /// wird gelesen, damit die Spalte zugeordnet werden kann, und danach
        /// verworfen. Es erzeugt kein Rechnungsfeld.
        /// </summary>
        DeliveryDate,

        UnitPrice,

        /// <summary>Der Rabatt der Position, in Prozent oder Euro.</summary>
        Allowance,

        /// <summary>
        /// Der Nettogesamtpreis der Position. Er wird gegen Menge mal
        /// Einzelpreis abzüglich Rabatt geprüft und nicht als eigener Wert weitergetragen.
        /// </summary>
        LineTotal,

        Vat,

        /// <summary>
        /// Der ausgeschriebene Steuerbetrag der Position – reine Evidenz.
        /// Stimmt er nicht, ist die Tabelle nicht verstanden.
        /// </summary>
        LineVatAmount,

        /// <summary>
        /// Der ausgeschriebene Bruttobetrag der Position – ebenfalls reine
        /// Evidenz.
        /// </summary>
        LineGrossTotal,
    }

    /// <param name="CloseFrom">
    /// Ab diesem Wort gilt <see cref="MaximumWordGapInPoints"/>.
    /// </param>
    /// <param name="Label">Die Beschriftung ohne Währungszusatz.</param>
    private sealed record HeaderAlias(ColumnRole Role, string[] Tokens, int CloseFrom, string Label);

    private sealed record HeaderSpan(
        ColumnRole Role,
        int StartIndex,
        int EndIndex,
        double Left,
        double Right,
        string NormalizedText);

    /// <param name="TextLimit">
    /// Bis hierhin darf ein fortlaufender Bezeichnungstext reichen: bis zur
    /// Beschriftung der nächsten Spalte.
    /// </param>
    private sealed record HeaderColumn(
        ColumnRole Role, double Minimum, double Maximum, double TextLimit);

    /// <param name="QuantityUnitCode">
    /// Die Einheit, die bereits in der Mengenbeschriftung steht („Stunden“).
    /// </param>
    private sealed record HeaderLayout(
        PdfTextLine Line, IReadOnlyList<HeaderColumn> Columns, string? QuantityUnitCode)
    {
        /// <summary>Zählt ein Minus vor Mengen und Beträgen?</summary>
        public bool IsSigned { get; init; }

        /// <summary>„%“ oder „€“ aus der Beschriftung der Rabattspalte, sonst leer.</summary>
        public string AllowanceSign { get; init; } = string.Empty;

        public bool Has(ColumnRole role) => Columns.Any(column => column.Role == role);
    }

    [GeneratedRegex(
        @"^[+]?(?:\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,4})?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex GermanQuantity();

    /// <summary>
    /// Menge und unmittelbar folgende Mengeneinheit, etwa <c>4,00 HUR</c>,
    /// <c>2,5 Stunden</c> oder <c>1,00 C62</c>. Die Einheit ist bewusst nur ein
    /// einzelnes Wort: Alles darüber hinaus ist Fließtext und keine Einheit.
    ///
    /// **Der Einheitenteil ist alphanumerisch, nicht rein alphabetisch.**
    /// UN/ECE-Codes tragen Ziffern – <c>C62</c> für Stück ist der häufigste
    /// überhaupt. Nur Buchstaben zuzulassen ließ <c>HUR</c> durch und
    /// <c>C62</c> auffliegen; weil eine nicht verstandene Zeile die ganze
    /// Tabelle verwirft, fiel damit eine vollständige Rechnung an einer
    /// einzigen Zeile.
    ///
    /// Dieses Muster entscheidet **nur über die Form**. Ob es die Einheit
    /// überhaupt gibt, entscheidet unverändert <see cref="TryMapUnit"/> gegen
    /// <see cref="UnitMappings"/> und <see cref="UnitCodeList"/>. Ein
    /// alphanumerischer Token wird also bis zu dieser Allowlist durchgereicht
    /// und dort abgelehnt, wenn er nicht dazugehört – die Form wird
    /// durchlässiger, die fachliche Prüfung nicht.
    /// </summary>
    [GeneratedRegex(
        @"^(?<menge>[+]?(?:\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,4})?)\s+(?<einheit>[\p{L}\d²³]{1,12}\.?)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex QuantityWithUnit();

    [GeneratedRegex(
        @"^(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2})(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MoneyCell();

    /// <summary>
    /// Ein Einzelpreis darf genauer sein als ein Cent. Vier Stellen nimmt auch
    /// das Formular an; mehr würde dort abgelehnt.
    /// </summary>
    [GeneratedRegex(
        @"^(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2,4})(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PriceCell();

    /// <summary>Ein Rabatt mit oder ohne Zeichen; leer oder ein Strich heißt keiner.</summary>
    [GeneratedRegex(
        @"^(?:[-–]|[-–]?\s*(?<wert>(?:\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,4})?)\s*(?<zeichen>%|€|EUR)?)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AllowanceCell();

    [GeneratedRegex(
        @"^(?<satz>7|19)(?:,0+)?\s*%?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex VatCell();

    [GeneratedRegex(@"^(?:0(?:,0+)?\s*%?)?$", RegexOptions.CultureInvariant)]
    private static partial Regex EmptyOrZeroRate();
}
