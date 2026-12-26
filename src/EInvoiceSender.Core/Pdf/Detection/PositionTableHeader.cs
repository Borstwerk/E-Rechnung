using System.Globalization;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <param name="TextLimit">
/// Bis hierhin darf ein fortlaufender Bezeichnungstext reichen: bis zur
/// Beschriftung der nächsten Spalte.
/// </param>
internal sealed record HeaderColumn(
    ColumnRole Role, double Minimum, double Maximum, double TextLimit);

/// <param name="QuantityUnitCode">
/// Die Einheit, die bereits in der Mengenbeschriftung steht („Stunden“).
/// </param>
internal sealed record HeaderLayout(
    PdfTextLine Line, IReadOnlyList<HeaderColumn> Columns, string? QuantityUnitCode)
{
    /// <summary>Zählt ein Minus vor Mengen und Beträgen?</summary>
    public bool IsSigned { get; init; }

    /// <summary>„%“ oder „€“ aus der Beschriftung der Rabattspalte, sonst leer.</summary>
    public string AllowanceSign { get; init; } = string.Empty;

    public bool Has(ColumnRole role) => Columns.Any(column => column.Role == role);
}

/// <summary>Liest den Tabellenkopf: bekannte Beschriftungen, ihre Reihenfolge und die Spaltengrenzen.</summary>
internal static class PositionTableHeader
{
    private const double MaximumHeaderRowDistanceInPoints = 24d;

    /// <summary>So viele Zeilen darf ein Kopf höchstens haben.</summary>
    private const int MaximumHeaderRows = 3;

    /// <summary>
    /// Größter Abstand zwischen zwei Wörtern desselben Textes. Was
    /// weiter auseinandersteht, gehört zu verschiedenen Spalten.
    /// </summary>
    public const double MaximumWordGapInPoints = 6d;

    private const string HourColumnLabel = "stunden";
    private const string HourUnitCode = "HUR";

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

    /// <summary>
    /// Ersetzt zwei oder drei Kopfzeilen durch eine, wenn sie zusammen einen
    /// bekannten Tabellenkopf ergeben. Alle anderen Zeilen bleiben, wie sie
    /// sind.
    /// </summary>
    public static List<PdfTextLine> JoinHeaderRows(IReadOnlyList<PdfTextLine> lines)
    {
        var joined = new List<PdfTextLine>(lines.Count);

        for (int index = 0; index < lines.Count; index++)
        {
            (PdfTextLine line, int rows) = JoinHeaderFrom(lines, index);
            joined.Add(line);
            index += rows - 1;
        }

        return joined;
    }

    /// <summary>
    /// Der längste bekannte Kopf, der in dieser Zeile beginnt, und wie viele
    /// Zeilen er umfasst. Ohne einen solchen bleibt die Zeile allein.
    ///
    /// Drei Zeilen entstehen auch, wenn „Pos.“ mittig neben „Einzel-“ über
    /// „preis“ steht. Die ersten beiden ergeben dann noch keinen Kopf.
    /// </summary>
    private static (PdfTextLine Line, int Rows) JoinHeaderFrom(IReadOnlyList<PdfTextLine> lines, int first)
    {
        (PdfTextLine Line, int Rows) best = (lines[first], 1);
        PdfTextLine joined = lines[first];

        for (int rows = 2; rows <= MaximumHeaderRows && first + rows <= lines.Count; rows++)
        {
            PdfTextLine lower = lines[first + rows - 1];
            double distance = lower.Top - joined.Top;

            // Ist schon die untere Zeile allein ein Kopf, gehört das darüber nicht dazu.
            if (joined.PageNumber != lower.PageNumber
                || distance is <= 0d or > MaximumHeaderRowDistanceInPoints
                || TryBuildHeader(lower) is not null)
            {
                break;
            }

            // Eine reine Währungszeile liest die Tabelle selbst, und zwar nur einmal.
            if (TryBuildHeader(joined) is { } above && PositionRowReader.IsCurrencyRow(lower, above, joined.Top))
            {
                break;
            }

            // Dasselbe gilt, wenn die unteren beiden Zeilen für sich ein Kopf sind.
            if (rows > 2
                && best.Rows == 1
                && IsHeader(TwoLineHeader.Join(lines[first + rows - 2], lower, MaximumWordGapInPoints)))
            {
                break;
            }

            if (TwoLineHeader.Join(joined, lower, MaximumWordGapInPoints) is not { } next)
            {
                break;
            }

            joined = next;

            if (IsHeader(joined))
            {
                best = (joined, rows);
            }
        }

        return best;
    }

    private static bool IsHeader(PdfTextLine? line) => line is not null && TryBuildHeader(line) is not null;

    /// <summary>
    /// Liest die Zeile als Tabellenkopf. Liefert <see langword="null"/>, sobald
    /// ein Wort unbekannt oder der Aufbau nicht eindeutig ist.
    /// </summary>
    public static HeaderLayout? TryBuildHeader(PdfTextLine line)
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

        if (SelectLabels(tokens, normalized) is not { } selected
            || !HasMandatoryColumns(selected)
            || !CoverEveryWordOnce(selected, tokens.Length))
        {
            return null;
        }

        HeaderSpan[] ordered = [.. selected.OrderBy(span => span.Left)];

        if (ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.Right >= pair.Second.Left)
            || !HasSupportedOrder([.. ordered.Select(span => span.Role)])
            || HasUnclearMeaning(ordered))
        {
            return null;
        }

        return new HeaderLayout(line, BuildColumns(ordered), CountsHours(ordered) ? HourUnitCode : null)
        {
            AllowanceSign = ReadAllowanceSign(ordered.Where(span => span.Role == ColumnRole.Allowance)
                .Select(span => string.Concat(normalized[span.StartIndex..(span.EndIndex + 1)]))
                .FirstOrDefault(string.Empty)),
        };
    }

    /// <summary>
    /// Baut den Kopf aus einer Zuordnung des Anwenders. Hier ist jede
    /// Beschriftung erlaubt; Reihenfolge und Abgrenzung der Spalten gelten
    /// wie sonst auch. Die Lage kommt immer aus der aktuellen PDF.
    /// </summary>
    /// <param name="line">Die Zeile mit den Überschriften, bei mehreren schon zusammengesetzt.</param>
    /// <param name="columns">Je Überschrift die Rolle und ihre Wörter, von links nach rechts.</param>
    public static HeaderLayout? TryBuildAssigned(
        PdfTextLine line, IReadOnlyList<(ColumnRole Role, IReadOnlyList<PdfTextToken> Words)> columns)
    {
        HeaderSpan[] spans =
        [
            .. columns.Select(column => new HeaderSpan(
                column.Role, 0, 0, column.Words[0].Left, column.Words[^1].Right,
                string.Concat(column.Words.Select(word => NormalizeHeaderToken(word.Text))))),
        ];

        if (spans.Any(span => span.Right <= span.Left)
            || spans.Zip(spans.Skip(1)).Any(pair => pair.First.Right >= pair.Second.Left)
            || !HasSupportedOrder([.. spans.Select(span => span.Role).Where(role => role != ColumnRole.Ignored)]))
        {
            return null;
        }

        return new HeaderLayout(line, BuildColumns(spans), CountsHours(spans) ? HourUnitCode : null)
        {
            AllowanceSign = ReadAllowanceSign(
                spans.Where(span => span.Role == ColumnRole.Allowance)
                    .Select(span => span.NormalizedText)
                    .FirstOrDefault(string.Empty)),
        };
    }

    /// <summary>
    /// Die Rolle einer vollständig bekannten Beschriftung, sonst
    /// <see langword="null"/>.
    /// </summary>
    public static ColumnRole? KnownRole(IEnumerable<string> words)
    {
        string[] normalized = [.. words.Select(NormalizeHeaderToken)];
        ColumnRole[] roles =
        [
            .. HeaderAliases.Where(alias => alias.Tokens.SequenceEqual(normalized))
                .Select(alias => alias.Role).Distinct(),
        ];

        return roles is [var role] ? role : null;
    }

    /// <summary>
    /// Sucht zu jeder Rolle ihre Beschriftung. Liefert <see langword="null"/>,
    /// wenn eine Rolle zwei gleich gute hat.
    /// </summary>
    private static List<HeaderSpan>? SelectLabels(PdfTextToken[] tokens, string[] normalized)
    {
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

        return selected;
    }

    /// <summary>
    /// Die Einheitsspalte ist ausdrücklich **nicht** dabei. Sehr viele
    /// Rechnungen führen keine; die Menge steht dort ohne Einheit. Das ist
    /// eine Lücke im Dokument und kein unsicherer Aufbau – die Tabelle
    /// deswegen zu verwerfen hieß, eine sichere Aussage wegzuwerfen.
    /// </summary>
    private static bool HasMandatoryColumns(List<HeaderSpan> selected)
        => new[] { ColumnRole.Description, ColumnRole.Quantity, ColumnRole.UnitPrice }
            .All(role => selected.Count(span => span.Role == role) == 1);

    /// <summary>Gehört jedes Wort der Zeile zu genau einer Beschriftung?</summary>
    private static bool CoverEveryWordOnce(List<HeaderSpan> selected, int wordCount)
    {
        int[] covered =
        [
            .. selected.SelectMany(span => Enumerable.Range(
                span.StartIndex, span.EndIndex - span.StartIndex + 1)),
        ];

        return covered.Length == wordCount && covered.Distinct().Count() == wordCount;
    }

    /// <summary>Bekannte Überschriften, die zusammen trotzdem offenlassen, was gemeint ist.</summary>
    private static bool HasUnclearMeaning(HeaderSpan[] ordered)
    {
        // „Stunden“ nennt die Einheit bereits. Eine zweite Angabe daneben
        // wäre ein Widerspruch, den hier niemand auflösen kann.
        if (CountsHours(ordered) && ordered.Any(span => span.Role == ColumnRole.Unit))
        {
            return true;
        }

        HeaderSpan unitPrice = ordered.Single(span => span.Role == ColumnRole.UnitPrice);

        return unitPrice.NormalizedText == "preis"
               && ordered.All(span => span.Role != ColumnRole.LineTotal);
    }

    private static bool CountsHours(HeaderSpan[] ordered)
        => ordered.Any(span => span.Role == ColumnRole.Quantity
                               && span.NormalizedText == HourColumnLabel);

    /// <summary>Die Grenze zweier Spalten liegt in der Mitte zwischen ihren Beschriftungen.</summary>
    private static List<HeaderColumn> BuildColumns(HeaderSpan[] ordered)
    {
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

        return columns;
    }

    private static string ReadAllowanceSign(string label)
        => label.EndsWith('%') ? "%"
            : label.EndsWith('€') || label.EndsWith("eur", StringComparison.Ordinal) ? "€"
            : string.Empty;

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

    /// <summary>Stehen die Spalten in einer Reihenfolge, die eindeutig zu lesen ist?</summary>
    public static bool HasSupportedOrder(IReadOnlyList<ColumnRole> columns)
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
        if (columns.Contains(ColumnRole.Unit))
        {
            int unit = IndexOf(columns, ColumnRole.Unit);

            if (!(quantity < unit && unit < (quantityFirst ? description : price)))
            {
                return false;
            }
        }

        if (columns.Contains(ColumnRole.Position)
            && IndexOf(columns, ColumnRole.Position) > Math.Min(description, quantity))
        {
            return false;
        }

        if (columns.Contains(ColumnRole.ArticleNumber))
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
        if (columns.Contains(ColumnRole.Allowance)
            && (IndexOf(columns, ColumnRole.Allowance) < price
                || (columns.Contains(ColumnRole.LineTotal)
                    && IndexOf(columns, ColumnRole.Allowance) > IndexOf(columns, ColumnRole.LineTotal))))
        {
            return false;
        }

        // Alle Ergebnisspalten stehen rechts vom Einzelpreis. Eine Summe
        // links davon wäre kein bekannter Rechnungsaufbau.
        return columns
            .Where(column => column is ColumnRole.LineTotal or ColumnRole.Vat
                             or ColumnRole.LineVatAmount or ColumnRole.LineGrossTotal)
            .All(column => IndexOf(columns, column) > price);
    }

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
    public static string NormalizeHeaderToken(string text)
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

    private static int IndexOf(IReadOnlyList<ColumnRole> columns, ColumnRole role)
        => Enumerable.Range(0, columns.Count).Single(index => columns[index] == role);

    private static double Midpoint(double left, double right) => left + ((right - left) / 2d);

    private static HeaderAlias Alias(ColumnRole role, params string[] tokens)
        => new(role, tokens, tokens.Length, string.Join("", tokens));

    /// <summary>
    /// Eine Beschriftung, deren Wörter dicht beieinanderstehen müssen, weil
    /// sie sonst zwei Spalten benennen könnten.
    /// </summary>
    private static HeaderAlias CloseAlias(ColumnRole role, params string[] tokens)
        => new(role, tokens, 1, string.Join("", tokens));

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
}
