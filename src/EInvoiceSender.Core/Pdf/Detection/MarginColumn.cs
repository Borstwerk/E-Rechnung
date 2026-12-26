namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Findet am Seitenrand eine Spalte mit Kontaktdaten, wie manches Briefpapier
/// sie hat. Ihre Wörter stehen sonst mitten in den Zeilen der Tabelle.
///
/// Eine übergangene Tabellenspalte wäre schlimmer als eine nicht gelesene
/// Tabelle. Deshalb muss alles zugleich dafür sprechen, dass die Spalte nicht
/// zur Tabelle gehört.
/// </summary>
internal static class MarginColumn
{
    /// <summary>Weiter als dieser Abstand reicht eine Lücke innerhalb der Spalte nicht.</summary>
    private const double MaximumGapInPoints = 40d;

    /// <summary>
    /// So nah am Kopf darf in der Spalte keine bekannte Überschrift stehen. Das
    /// reicht für einen Kopf über drei Zeilen.
    /// </summary>
    private const double HeadingDistanceInPoints = 30d;

    /// <summary>So viele Grenzen werden höchstens versucht, damit lange Dokumente nicht aufhalten.</summary>
    private const int MaximumAttempts = 12;

    /// <summary>
    /// Liest die Tabelle ohne die Randspalte. Liefert <see langword="null"/>,
    /// wenn es keine gibt oder die Tabelle auch ohne sie nicht aufgeht.
    /// </summary>
    /// <param name="lines">Alle Textzeilen des Dokuments.</param>
    /// <param name="read">Das gewöhnliche Lesen, mit allen seinen Prüfungen.</param>
    public static PositionDetectionResult? ReadWithout(
        IReadOnlyList<PdfTextLine> lines, Func<IReadOnlyList<PdfTextLine>, PositionDetectionResult> read)
        => Edges(lines)
            .Select(edge => ReadWithout(lines, edge, read))
            .FirstOrDefault(result => result is not null);

    private static PositionDetectionResult? ReadWithout(
        IReadOnlyList<PdfTextLine> lines,
        Edge edge,
        Func<IReadOnlyList<PdfTextLine>, PositionDetectionResult> read)
    {
        Row[] rows = [.. lines.Select(line => Split(line, edge))];
        PositionDetectionResult result = read([.. rows.Where(row => row.Rest is not null).Select(row => row.Rest!)]);

        return result.HasPositions && IsOutsideTable(rows, edge, result) ? result : null;
    }

    /// <summary>
    /// Die möglichen Grenzen, zuerst die mit der schmalsten Spalte. Gesucht
    /// wird nur neben einer Zeile, die wie ein Tabellenkopf aussieht, und nur
    /// außerhalb ihrer bekannten Überschriften.
    /// </summary>
    private static IEnumerable<Edge> Edges(IReadOnlyList<PdfTextLine> lines)
        => lines
            .Select(line => (Line: line, Headings: KnownHeadings(line)))
            .Where(candidate => candidate.Headings.Length > 0)
            .SelectMany(candidate => EdgesBeside(
                [.. lines.Where(line => line.PageNumber == candidate.Line.PageNumber)],
                candidate.Headings.Min(token => token.Left),
                candidate.Headings.Max(token => token.Right)))
            .Distinct()
            .Take(MaximumAttempts);

    /// <summary>
    /// Was sich ohne die Tabelle sagen lässt: Auf der Seite steht ein Teil des
    /// Textes in eigenen Zeilen, und keiner davon nennt einen Betrag.
    /// </summary>
    private static bool CanBeContact(PdfTextLine[] page, Edge edge)
        => Array.Exists(page, line => line.Tokens.Count > 0 && line.Tokens.All(edge.Contains))
           && !MentionsMoney(page.SelectMany(line => line.Tokens).Where(edge.Contains));

    private static IEnumerable<Edge> EdgesBeside(PdfTextLine[] page, double tableLeft, double tableRight)
    {
        PdfTextToken[] words = [.. page.SelectMany(line => line.Tokens)];
        IEnumerable<Edge> right = words.Select(token => token.Left).Where(left => left > tableRight)
            .Select(Math.Floor).Distinct().OrderDescending().Select(left => new Edge(left, IsRight: true));
        IEnumerable<Edge> left = words.Select(token => token.Right).Where(end => end < tableLeft)
            .Select(Math.Ceiling).Distinct().Order().Select(end => new Edge(end, IsRight: false));

        return right.Concat(left).Where(edge => CanBeContact(page, edge));
    }

    /// <summary>
    /// Die bekannten Überschriften der Zeile. Leer, wenn es weniger als zwei
    /// verschiedene sind: Einzeln stehen solche Wörter in jedem Text.
    /// </summary>
    private static PdfTextToken[] KnownHeadings(PdfTextLine line)
    {
        (PdfTextToken Token, ColumnRole? Role)[] known =
        [
            .. line.Tokens.Select(token => (token, PositionTableHeader.KnownRole([token.Text])))
                .Where(entry => entry.Item2 is not null),
        ];

        return known.Select(entry => entry.Role).Distinct().Count() > 1
            ? [.. known.Select(entry => entry.Token)]
            : [];
    }

    private static bool IsOutsideTable(Row[] rows, Edge edge, PositionDetectionResult result)
    {
        PdfTextLine header = result.HeaderLine!;
        PdfTextLine end = result.EndLine!;
        Row[] page = [.. rows.Where(row => row.Line.PageNumber == header.PageNumber)];
        Row[] besideTable = [.. rows.Where(row => IsWithin(row.Line, header, end))];

        return IsSeparate(rows, header, end, edge.IsRight)
               && !rows.Where(row => row.Line.PageNumber >= header.PageNumber && row.Line.PageNumber <= end.PageNumber)
                   .Any(row => MentionsMoney(row.Margin))
               && !page.Where(row => Math.Abs(row.Line.Top - header.Top) <= HeadingDistanceInPoints)
                   .SelectMany(row => row.Margin)
                   .Any(token => PositionTableHeader.KnownRole([token.Text]) is not null)
               && besideTable.Any(row => row.Rest is null)
               && ReachesBeyond(page, header, end)
               && LeavesOnePositionAlone(besideTable, result);
    }

    /// <summary>
    /// Eine Tabellenspalte hat in jeder Zeile einen Wert. Neben mindestens
    /// einer Position muss die Spalte deshalb leer sein. Die Zeile der Position
    /// steht als zweiter Beleg hinter dem Kopf.
    /// </summary>
    private static bool LeavesOnePositionAlone(Row[] besideTable, PositionDetectionResult result)
        => result.Lines.Any(position => besideTable.Any(
            row => row.Margin.Length == 0 && row.Rest?.Text == position.Evidence[1]));

    /// <summary>
    /// Kontaktdaten beginnen über der Tabelle oder laufen unter ihr weiter,
    /// und zwar ohne große Lücke. Ein Block weiter oben zählt nicht dazu.
    /// </summary>
    private static bool ReachesBeyond(Row[] page, PdfTextLine header, PdfTextLine end)
    {
        double[] tops = [.. page.Where(row => row.Margin.Length > 0).Select(row => row.Line.Top).Order()];
        double bottom = end.PageNumber == header.PageNumber ? end.Top : double.PositiveInfinity;
        double[] inside = [.. tops.Where(top => top >= header.Top && top <= bottom)];

        return inside.Length > 0
               && (tops.Any(top => top < header.Top && inside[0] - top <= MaximumGapInPoints)
                   || tops.Any(top => top > bottom && top - inside[^1] <= MaximumGapInPoints));
    }

    private static bool IsWithin(PdfTextLine line, PdfTextLine header, PdfTextLine end)
        => (line.PageNumber > header.PageNumber
            || (line.PageNumber == header.PageNumber && line.Top >= header.Top))
           && (line.PageNumber < end.PageNumber
               || (line.PageNumber == end.PageNumber && line.Top <= end.Top));

    /// <summary>
    /// Vom Kopf bis zur letzten Zeile mit einem Betrag bleibt zwischen Tabelle
    /// und Spalte durchgehend mehr als ein Wortabstand frei. Sonst wäre die
    /// Spalte zu schmal angesetzt, und ein längeres Wort daraus geriete in
    /// eine Beschreibung oder in den Grund eines Rabatts.
    /// </summary>
    private static bool IsSeparate(Row[] rows, PdfTextLine header, PdfTextLine end, bool isRight)
    {
        PdfTextLine last = rows.Where(row => row.Line.PageNumber == end.PageNumber && row.Rest is { } rest
                                             && PositionTablePages.HasAmount(rest))
            .Select(row => row.Rest!).Append(end).MaxBy(line => line.Top)!;
        Row[] beside = [.. rows.Where(row => IsWithin(row.Line, header, last))];
        PdfTextToken[] margin = [.. beside.SelectMany(row => row.Margin)];
        PdfTextToken[] table = [.. beside.Where(row => row.Rest is not null).SelectMany(row => row.Rest!.Tokens)];

        return margin.Length > 0
               && (isRight
                   ? margin.Min(token => token.Left) - table.Max(token => token.Right)
                   : table.Min(token => token.Left) - margin.Max(token => token.Right))
               > PositionTableHeader.MaximumWordGapInPoints;
    }

    private static bool MentionsMoney(IEnumerable<PdfTextToken> words)
        => words.Any(word => word.Text.Contains('%', StringComparison.Ordinal)
                             || word.Text.Contains('€', StringComparison.Ordinal)
                             || word.Text.Contains("EUR", StringComparison.Ordinal)
                             || PositionTablePages.HasAmount(word.Text));

    private static Row Split(PdfTextLine line, Edge edge)
    {
        PdfTextToken[] margin = [.. line.Tokens.Where(edge.Contains)];

        if (margin.Length == 0)
        {
            return new Row(line, line, margin);
        }

        PdfTextToken[] rest = [.. line.Tokens.Where(token => !edge.Contains(token))];

        return new Row(line, rest.Length == 0 ? null : line with
        {
            Text = string.Join(' ', rest.Select(token => token.Text)),
            Segments = [.. rest.Select(token => new PdfTextSegment(token.Text, token.Left))],
            Tokens = rest,
        }, margin);
    }

    /// <param name="At">Die waagerechte Stelle, an der die Spalte beginnt oder endet.</param>
    /// <param name="IsRight">Steht die Spalte am rechten Rand?</param>
    private readonly record struct Edge(double At, bool IsRight)
    {
        public bool Contains(PdfTextToken token) => IsRight ? token.Left >= At : token.Right <= At;
    }

    /// <param name="Line">Die Zeile, wie sie in der PDF steht.</param>
    /// <param name="Rest">Dieselbe Zeile ohne die Randspalte. Fehlt, wenn nichts übrig bleibt.</param>
    /// <param name="Margin">Die Wörter in der Randspalte.</param>
    private sealed record Row(PdfTextLine Line, PdfTextLine? Rest, PdfTextToken[] Margin);
}
