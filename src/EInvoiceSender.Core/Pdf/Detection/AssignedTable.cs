namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Sucht einen zugeordneten Tabellenkopf in der aktuellen PDF und liest die
/// Tabelle darunter.
///
/// Zuordnung im Fenster und gemerkter Aufbau nehmen denselben Weg. Was im
/// Fenster aufgeht, geht deshalb auch bei der nächsten Rechnung auf.
/// </summary>
internal static class AssignedTable
{
    /// <summary>So viele Zeilen darf ein Kopf höchstens haben.</summary>
    public const int MaximumRows = 3;

    public static PositionDetectionResult Read(PositionSource source, TableLayout layout)
    {
        (IReadOnlyList<PdfTextLine> lines, HeaderLayout[] headers) = Find(source.Lines, layout);

        return PositionDetector.DetectBelow(lines, headers, source.Totals, source.SmallBusiness, source.IsSigned);
    }

    /// <summary>
    /// Findet jede Stelle mit genau diesen Überschriften. Ein Kopf über
    /// mehrere Zeilen ist im Ergebnis zu einer Zeile zusammengesetzt.
    /// </summary>
    public static (IReadOnlyList<PdfTextLine> Lines, HeaderLayout[] Headers) Find(
        IReadOnlyList<PdfTextLine> lines, TableLayout layout)
    {
        IReadOnlyList<string> expected = layout.Words;
        var remaining = new List<PdfTextLine>(lines.Count);
        var headers = new List<HeaderLayout>();

        for (int index = 0; index < lines.Count; index++)
        {
            int rows = 1;

            while (rows <= MaximumRows && !HasWords(lines, index, rows, expected))
            {
                rows++;
            }

            if (rows <= MaximumRows
                && JoinRows(lines, index, rows) is { } line
                && PositionTableHeader.TryBuildAssigned(line, Columns(line, layout)) is { } header)
            {
                remaining.Add(line);
                headers.Add(header);
                index += rows - 1;
                continue;
            }

            remaining.Add(lines[index]);
        }

        return (remaining, [.. headers]);
    }

    /// <summary>
    /// Setzt untereinander stehende Kopfzeilen zu einer zusammen. Liefert
    /// <see langword="null"/>, wenn sie nicht auf einer Seite stehen oder ein
    /// Wort zu mehreren Spalten gehören könnte.
    /// </summary>
    public static PdfTextLine? JoinRows(IReadOnlyList<PdfTextLine> lines, int first, int count)
    {
        if (first < 0 || count is < 1 or > MaximumRows || first + count > lines.Count)
        {
            return null;
        }

        PdfTextLine? joined = lines[first];

        for (int index = first + 1; index < first + count && joined is not null; index++)
        {
            joined = lines[index].PageNumber == joined.PageNumber && lines[index].Top > joined.Top
                ? TwoLineHeader.Join(joined, lines[index], PositionTableHeader.MaximumWordGapInPoints)
                : null;
        }

        return joined;
    }

    private static bool HasWords(
        IReadOnlyList<PdfTextLine> lines, int first, int count, IReadOnlyList<string> expected)
    {
        // Ein Trennstrich am Zeilenende verbindet zwei Wörter. Weniger als
        // erwartet können es deshalb nie sein.
        if (first + count > lines.Count
            || lines.Skip(first).Take(count).Sum(line => line.Tokens.Count) < expected.Count
            || JoinRows(lines, first, count) is not { } line)
        {
            return false;
        }

        return line.Tokens.OrderBy(token => token.Left)
            .Select(token => PositionTableHeader.NormalizeHeaderToken(token.Text))
            .SequenceEqual(expected);
    }

    private static List<(ColumnRole Role, IReadOnlyList<PdfTextToken> Words)> Columns(
        PdfTextLine line, TableLayout layout)
    {
        PdfTextToken[] tokens = [.. line.Tokens.OrderBy(token => token.Left)];
        var columns = new List<(ColumnRole Role, IReadOnlyList<PdfTextToken> Words)>(layout.Headings.Count);
        int start = 0;

        foreach (TableHeading heading in layout.Headings)
        {
            int end = start + TableLayout.WordsOf(heading.Text).Length;
            columns.Add((heading.Role, tokens[start..end]));
            start = end;
        }

        return columns;
    }
}
