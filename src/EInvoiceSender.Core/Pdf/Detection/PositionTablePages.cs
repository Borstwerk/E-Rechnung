using System.Text.RegularExpressions;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Setzt eine Positionstabelle zusammen, die sich über mehrere Seiten zieht.
///
/// Eine Fortsetzung gilt nur, wenn auf der direkt folgenden Seite derselbe
/// Tabellenkopf an derselben waagerechten Stelle steht. Alles andere könnte
/// eine zweite, unabhängige Tabelle sein.
/// </summary>
internal static partial class PositionTablePages
{
    private const double PlaceToleranceInPoints = 2.5;

    /// <summary>Gehören alle Tabellenköpfe zu einer einzigen Tabelle?</summary>
    public static bool FormOneTable(IReadOnlyList<PdfTextLine> headers)
        => headers.Count > 0
           && headers.Zip(headers.Skip(1)).All(pair =>
               pair.Second.PageNumber == pair.First.PageNumber + 1
               && HaveSamePlace(pair.First, pair.Second));

    /// <summary>
    /// Alle Zeilen unter den Tabellenköpfen in Lesereihenfolge. Die Köpfe der
    /// Folgeseiten bleiben als Marken für den Seitenwechsel enthalten.
    /// </summary>
    public static PdfTextLine[] Body(IReadOnlyList<PdfTextLine> lines, IReadOnlyList<PdfTextLine> headers)
    {
        var body = new List<PdfTextLine>();

        for (int index = 0; index < headers.Count; index++)
        {
            List<PdfTextLine> page = PageLines(lines, headers[index].PageNumber);

            if (index + 1 < headers.Count)
            {
                RemoveFooter(page, PageLines(lines, headers[index + 1].PageNumber));
            }

            body.AddRange(page.Where(line => line.Top > headers[index].Top
                                             || (index > 0 && line == headers[index])));
        }

        return [.. body];
    }

    /// <summary>Nennt die Zeile einen Betrag? Dann darf sie nicht unbemerkt wegfallen.</summary>
    public static bool HasAmount(PdfTextLine line) => HasAmount(line.Text);

    /// <summary>Nennt der Text einen Betrag?</summary>
    public static bool HasAmount(string text) => Amount().IsMatch(text);

    private static List<PdfTextLine> PageLines(IReadOnlyList<PdfTextLine> lines, int page)
        => [.. lines.Where(line => line.PageNumber == page).OrderBy(line => line.Top)];

    /// <summary>
    /// Entfernt die Fußzeile: die untersten Zeilen, die auf der nächsten Seite
    /// an derselben Stelle wieder stehen. Seitenzahlen dürfen abweichen. Ohne
    /// diesen Schritt würde sie zur Beschreibung der letzten Position.
    /// </summary>
    private static void RemoveFooter(List<PdfTextLine> page, List<PdfTextLine> nextPage)
    {
        while (page.Count > 0
               && nextPage.Any(next => Math.Abs(next.Top - page[^1].Top) <= PlaceToleranceInPoints
                                       && IsSameFooter(page[^1], next)))
        {
            page.RemoveAt(page.Count - 1);
        }
    }

    private static bool IsSameFooter(PdfTextLine line, PdfTextLine next)
        => HasAmount(line)
            ? line.Text == next.Text
            : Digits().Replace(line.Text, "#") == Digits().Replace(next.Text, "#");

    private static bool HaveSamePlace(PdfTextLine first, PdfTextLine second)
        => first.Text == second.Text
           && first.Tokens.Zip(second.Tokens).All(pair =>
               Math.Abs(pair.First.Left - pair.Second.Left) <= PlaceToleranceInPoints);

    [GeneratedRegex(@"\d,\d{2}", RegexOptions.CultureInvariant)]
    private static partial Regex Amount();

    [GeneratedRegex(@"\d+", RegexOptions.CultureInvariant)]
    private static partial Regex Digits();
}
