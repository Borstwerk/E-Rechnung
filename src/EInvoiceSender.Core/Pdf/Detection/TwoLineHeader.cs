namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Setzt zwei untereinander stehende Kopfzeilen je Spalte zu einer zusammen,
/// etwa „Einzel-“ über „preis“.
///
/// Hier geht es nur um die Lage auf der Seite. Ob das Ergebnis eine bekannte
/// Beschriftung ist, entscheidet danach dieselbe Prüfung wie bei einem
/// einzeiligen Kopf.
/// </summary>
internal static class TwoLineHeader
{
    /// <summary>
    /// Verbindet beide Zeilen oder liefert <see langword="null"/>, wenn ein
    /// Text der einen Zeile zu mehreren der anderen gehören könnte.
    /// </summary>
    public static PdfTextLine? Join(PdfTextLine upper, PdfTextLine lower, double maximumWordGap)
    {
        List<List<PdfTextToken>> upperCells = Cells(upper, maximumWordGap);
        List<List<PdfTextToken>> lowerCells = Cells(lower, maximumWordGap);

        if (upperCells.Any(cell => lowerCells.Count(other => Overlap(cell, other)) > 1)
            || lowerCells.Any(cell => upperCells.Count(other => Overlap(cell, other)) > 1))
        {
            return null;
        }

        var tokens = new List<PdfTextToken>();

        foreach (List<PdfTextToken> cell in upperCells)
        {
            List<PdfTextToken>? below = lowerCells.Find(other => Overlap(cell, other));
            tokens.AddRange(below is null ? cell : Stack(cell, below));
        }

        tokens.AddRange(lowerCells
            .Where(cell => !upperCells.Any(other => Overlap(cell, other)))
            .SelectMany(cell => cell));
        tokens.Sort((first, second) => first.Left.CompareTo(second.Left));

        // Die untere Zeile gibt die Höhe vor: Darunter beginnt die Tabelle.
        return new PdfTextLine(
            string.Join(' ', tokens.Select(token => token.Text)), lower.PageNumber, lower.Top,
            [.. tokens.Select(token => new PdfTextSegment(token.Text, token.Left))])
        {
            Tokens = tokens,
        };
    }

    /// <summary>Teilt eine Zeile dort, wo der Abstand zweier Wörter zu groß für einen Text ist.</summary>
    public static List<List<PdfTextToken>> Cells(PdfTextLine line, double maximumWordGap)
    {
        var cells = new List<List<PdfTextToken>>();

        foreach (PdfTextToken token in line.Tokens.OrderBy(token => token.Left))
        {
            if (cells.Count > 0 && token.Left - cells[^1][^1].Right <= maximumWordGap)
            {
                cells[^1].Add(token);
            }
            else
            {
                cells.Add([token]);
            }
        }

        return cells;
    }

    private static bool Overlap(List<PdfTextToken> first, List<PdfTextToken> second)
        => first[0].Left < second[^1].Right && second[0].Left < first[^1].Right;

    /// <summary>
    /// Reiht die Wörter beider Zeilen lückenlos in die gemeinsame Breite der
    /// Spalte ein. Zwei verschiedene Spaltennamen übereinander stoßen dadurch
    /// aneinander, und der Kopf wird verworfen.
    /// </summary>
    private static IEnumerable<PdfTextToken> Stack(List<PdfTextToken> upper, List<PdfTextToken> lower)
    {
        List<string> words = [.. upper.Select(token => token.Text)];
        IEnumerable<string> rest = lower.Select(token => token.Text);

        if (words[^1].Length > 1 && words[^1][^1] is '-' or '\u00AD' or '\u2010')
        {
            words[^1] = words[^1][..^1] + lower[0].Text;
            rest = rest.Skip(1);
        }

        words.AddRange(rest);

        double left = Math.Min(upper[0].Left, lower[0].Left);
        double width = (Math.Max(upper[^1].Right, lower[^1].Right) - left) / words.Count;

        return words.Select((word, index) => new PdfTextToken(
            word, left + (index * width), left + ((index + 1) * width)));
    }
}
