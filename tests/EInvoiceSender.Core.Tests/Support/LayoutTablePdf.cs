namespace EInvoiceSender.Core.Tests.Support;

/// <summary>
/// Eine Spalte einer synthetischen Positionstabelle.
/// </summary>
/// <param name="Header">Die Beschriftung, wie sie im Tabellenkopf steht.</param>
/// <param name="HeaderLeft">Linke Kante der Beschriftung.</param>
/// <param name="CellAnchor">
/// Linke Kante der Zellen – oder bei <paramref name="RightAligned"/> deren
/// rechte Kante.
/// </param>
/// <param name="RightAligned">
/// Beträge stehen in Rechnungen rechtsbündig. Die Spaltengrenzen leitet der
/// Detektor aus dem Kopf ab; eine Zelle, die über ihre Spalte hinausragt, ist
/// nicht mehr eindeutig zuzuordnen. Genau deshalb steht die Geometrie hier
/// ausdrücklich und nicht geraten.
/// </param>
public sealed record TableColumn(
    string Header,
    double HeaderLeft,
    double CellAnchor,
    bool RightAligned = false)
{
    /// <summary>Eine linksbündige Textspalte – Kopf und Zellen an derselben Kante.</summary>
    public static TableColumn Text(string header, double left) => new(header, left, left);

    /// <summary>Eine rechtsbündige Betragsspalte.</summary>
    public static TableColumn Money(string header, double headerLeft, double cellRight)
        => new(header, headerLeft, cellRight, RightAligned: true);
}

/// <summary>
/// Baut synthetische Rechnungsseiten mit frei wählbarem Tabellenaufbau.
///
/// **Warum neben <see cref="PositionTablePdf"/> noch dieser Baustein:** Jener
/// bildet genau eine feste Spaltenfolge ab und ist damit für den
/// Phase-B-Durchstich richtig. Phase C prüft dagegen mehrere reale
/// Tabellenfamilien – mit und ohne Einheitsspalte, mit Lieferdatum, mit
/// finanziellen Kontrollspalten. Dafür muss der Aufbau selbst zum Parameter
/// werden.
///
/// Alle Seiten entstehen synthetisch. Es wandert keine fremde Rechnung, kein
/// Screenshot und keine echte Kundendatei in das Repository.
/// </summary>
public static class LayoutTablePdf
{
    private const double IntroTop = 32;
    private const double RowStep = 18;
    private const double GapBeforeTable = 14;
    private const double GapAfterHeader = 26;

    /// <summary>
    /// Setzt Kopfzeilen, Tabellenkopf, Positionszeilen und Summenblock
    /// zusammen. <paramref name="rows"/> enthält je Zeile genau so viele
    /// Zellen wie <paramref name="columns"/> Spalten hat; eine leere
    /// Zeichenkette lässt die Zelle weg.
    /// </summary>
    public static byte[] Create(
        IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        string net,
        string tax,
        string gross,
        string taxLabel = "Umsatzsteuer 19 %")
        => CreateInvoice(
            [
                "Muster IT GmbH · Musterstraße 10 · 18055 Rostock",
                "Rechnungsnummer: RE-2026-0815 · Rechnungsdatum: 09.08.2026",
                "Leistungsübersicht der digital erstellten Rechnung",
            ],
            columns,
            rows,
            [("Gesamt Netto", net), (taxLabel, tax), ("Gesamtbetrag", gross)],
            []);

    /// <summary>
    /// Wie <see cref="Create"/>, aber mit frei wählbaren Kopfzeilen,
    /// Summenzeilen und Hinweisen unter den Summen. Damit lassen sich die
    /// Beschriftungen verschiedener Rechnungsprogramme nachbilden.
    /// </summary>
    public static byte[] CreateInvoice(
        IReadOnlyList<string> intro,
        IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<(string Label, string Amount)> totals,
        IReadOnlyList<string> notes)
    {
        ArgumentNullException.ThrowIfNull(intro);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(totals);
        ArgumentNullException.ThrowIfNull(notes);

        var fragments = new List<PositionedPdfText>();
        double top = IntroTop;

        foreach (string line in intro)
        {
            fragments.Add(new PositionedPdfText(line, 56, top));
            top += RowStep;
        }

        top += GapBeforeTable;

        fragments.AddRange(columns.Select(
            column => new PositionedPdfText(column.Header, column.HeaderLeft, top)));

        top += GapAfterHeader;

        foreach (IReadOnlyList<string> row in rows)
        {
            if (row.Count != columns.Count)
            {
                throw new ArgumentException(
                    $"Die Zeile hat {row.Count} Zellen, der Kopf aber {columns.Count} Spalten.",
                    nameof(rows));
            }

            for (int index = 0; index < row.Count; index++)
            {
                if (row[index].Length > 0)
                {
                    fragments.Add(Cell(columns[index], row[index], top));
                }
            }

            top += RowStep;
        }

        double labelLeft = columns[0].HeaderLeft;
        double amountRight = columns[^1].RightAligned ? columns[^1].CellAnchor : 520;

        foreach ((string label, string amount) in totals)
        {
            fragments.Add(new PositionedPdfText(label, labelLeft, top));
            fragments.Add(Right(amount, amountRight, top));
            top += RowStep;
        }

        top += RowStep;

        foreach (string note in notes)
        {
            fragments.Add(new PositionedPdfText(note, 56, top));
            top += RowStep;
        }

        return TextPdfBuilder.CreatePositioned(fragments);
    }

    private static PositionedPdfText Cell(TableColumn column, string text, double top)
        => column.RightAligned
            ? Right(text, column.CellAnchor, top)
            : new PositionedPdfText(text, column.CellAnchor, top);

    private static PositionedPdfText Right(string text, double right, double top)
        => new(text, right - Width(text), top);

    /// <summary>
    /// Näherung der Helvetica-Breite. Sie muss nicht genau sein – nur gut
    /// genug, damit rechtsbündige Beträge in ihrer Spalte bleiben.
    /// </summary>
    private static double Width(string text)
        => text.Sum(character => character is '.' or ',' ? 2.78 : 5.56);
}
