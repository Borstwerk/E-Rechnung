using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-041-DET-02 – Tabellenköpfe über zwei Zeilen.
///
/// Zwei Positionen über 200,00 und 60,00. Nur der Kopf wechselt.
/// </summary>
public sealed class TwoLineHeaderTests : LayoutDetection
{
    private const double RowStep = 13;

    private static readonly string[] First = ["1", "Beratung", "2", "Std.", "100,00", "200,00"];
    private static readonly string[] Second = ["2", "Unterlagen", "3", "Stk.", "20,00", "60,00"];

    // Spalten: Position, Bezeichnung, Menge, Einheit, Einzelpreis, Gesamtpreis.
    private static readonly string[] Trennstrich = ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzel-", "Gesamt-"];
    private static readonly string[] Preis = ["", "", "", "", "preis", "preis"];

    /// <summary>Beschriftungen oben, unten oder gemischt; mit und ohne Trennstrich.</summary>
    public static TheoryData<string[], string[]> LesbareKöpfe => new()
    {
        { Trennstrich, Preis },
        { ["", "", "", "", "Einzel-", "Gesamt-"], ["Pos.", "Bezeichnung", "Menge", "Einheit", "preis", "preis"] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "", "", "netto", "netto"] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "", "", "in EUR", "in EUR"] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "", "", "(€)", "(€)"] },
        { ["Pos.", "Artikel-", "Menge", "Einheit", "Netto", "Gesamt"], ["", "bezeichnung", "", "", "Einzelpreis", "netto"] },
        { ["Pos.", "Beschreibung /", "Menge", "Ein-", "Einzelpreis", "Betrag"], ["", "Leistung", "", "heit", "", ""] },
    };

    [Theory]
    [MemberData(nameof(LesbareKöpfe))]
    public async Task ZweizeiligerKopfWirdVerstanden(string[] upper, string[] lower)
        => AssertBothLines(await DetectPages(Page([upper, lower, First, Second, .. Totals])));

    /// <summary>
    /// Alles, was zusammengesetzt keine bekannte Beschriftung ergibt, verwirft
    /// die Tabelle wie bisher.
    /// </summary>
    public static TheoryData<string[], string[]> UnklareKöpfe => new()
    {
        { Trennstrich, ["", "", "", "", "summe", "preis"] },
        { Trennstrich, ["", "", "", "", "", "preis"] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "", "", "brutto", ""] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "", "", "", "brutto"] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "", "", "in USD", "in USD"] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "", "", "je 100", ""] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"], ["", "", "bestellt", "", "", ""] },
        { ["Pos.", "Bezeichnung", "Menge", "", "Einzelpreis", "Gesamtpreis"], ["", "", "Einheit", "", "", ""] },
        { ["Pos.", "Bezeichnung", "Menge", "Einheit", "Preisbasis-", "Gesamtpreis"], ["", "", "", "", "menge", ""] },
    };

    [Theory]
    [MemberData(nameof(UnklareKöpfe))]
    public async Task UnklarerZweizeiligerKopfVerwirftDieTabelle(string[] upper, string[] lower)
        => Assert.Empty((await DetectPages(Page([upper, lower, First, Second, .. Totals]))).Lines);

    [Fact]
    public async Task DreizeiligerKopfVerwirftDieTabelle()
        => Assert.Empty((await DetectPages(
            Page([Trennstrich, Preis, ["", "", "", "", "netto", "netto"], First, Second, .. Totals]))).Lines);

    /// <summary>Die Währungszeile durfte schon bisher unter dem Kopf stehen.</summary>
    [Fact]
    public async Task WährungszeileUnterZweizeiligemKopfIstErlaubt()
        => AssertBothLines(await DetectPages(
            Page([Trennstrich, Preis, ["", "", "", "", "EUR", "EUR"], First, Second, .. Totals])));

    /// <summary>Ein Wort, das unter zwei Spalten zugleich steht, gehört zu keiner.</summary>
    [Fact]
    public async Task WortUnterZweiSpaltenVerwirftDieTabelle()
    {
        List<PositionedPdfText> page = Page([Trennstrich, Empty, First, Second, .. Totals]);
        page.Add(new PositionedPdfText("preispreispreispreispreispreispreis", 345, TableTop + RowStep));

        Assert.Empty((await DetectPages(page)).Lines);
    }

    [Fact]
    public void WortUnterZweiSpaltenWirdKeinerZugeordnet()
    {
        PdfTextLine upper = Line(("Einzel", 100, 130), ("Gesamt", 160, 190));

        Assert.Null(TwoLineHeader.Join(upper, Line(("preis", 110, 180)), 10));
        Assert.Null(TwoLineHeader.Join(Line(("Preis", 110, 180)), upper, 10));
    }

    /// <summary>Word trennt mit einem Zeichen, das in der PDF unsichtbar bleibt.</summary>
    [Theory]
    [InlineData("Einzel-")]
    [InlineData("Einzel\u00AD")]
    [InlineData("Einzel\u2010")]
    public void DerTrennstrichVerschwindet(string upper)
        => Assert.Equal(
            "Einzelpreis",
            TwoLineHeader.Join(Line((upper, 100, 130)), Line(("preis", 100, 125)), 10)!.Text);

    private static PdfTextLine Line(params (string Text, double Left, double Right)[] words)
        => new(
            string.Join(' ', words.Select(word => word.Text)), 1, 100,
            [.. words.Select(word => new PdfTextSegment(word.Text, word.Left))])
        {
            Tokens = [.. words.Select(word => new PdfTextToken(word.Text, word.Left, word.Right))],
        };

    [Fact]
    public async Task ZuWeitEntfernteZeileGehörtNichtZumKopf()
        => Assert.Empty((await DetectPages(
            Page([Trennstrich, Empty, Preis, First, Second, .. Totals]))).Lines);

    /// <summary>
    /// Bei einer Rechnung ohne Nummern könnte die erste Zeile unter dem Kopf
    /// eine Gruppe sein. Sie darf nicht im Kopf verschwinden.
    /// </summary>
    [Fact]
    public async Task GruppeUnterEinzeiligemKopfBleibtEineGruppe()
        => AssertBothLines(await DetectPages(Page(
            [
                ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"],
                ["Material", "", "", "", "", ""], First, Second,
                ["Summe Material", "", "", "", "", "260,00"], .. Totals,
            ])));

    [Fact]
    public async Task ZweizeiligerKopfAufJederSeite()
        => AssertBothLines(await DetectPages(
            Page([Trennstrich, Preis, First]),
            Page([Trennstrich, Preis, Second, .. Totals])));

    [Fact]
    public async Task AndererKopfAufDerZweitenSeiteVerwirftDieTabelle()
        => Assert.Empty((await DetectPages(
            Page([Trennstrich, Preis, First]),
            Page([Trennstrich, Second, .. Totals]))).Lines);

    // --------------------------------------------------------- Hilfsmittel

    private const double TableTop = 120;

    private static readonly string[] Empty = ["", "", "", "", "", ""];

    private static readonly string[][] Totals =
    [
        ["Gesamt Netto", "", "", "", "", "260,00"],
        ["Umsatzsteuer 19 %", "", "", "", "", "49,40"],
        ["Gesamtbetrag", "", "", "", "", "309,40"],
    ];

    private static readonly double[] Lefts = [30, 80, 220, 265, 340, 455];
    private static readonly double[] Rights = [0, 0, 0, 0, 395, 510];

    private Task<InvoiceDetectionResult> DetectPages(params IReadOnlyList<PositionedPdfText>[] pages)
        => Detect(TextPdfBuilder.CreatePositionedPages(pages));

    private static List<PositionedPdfText> Page(string[][] rows)
    {
        List<PositionedPdfText> page =
        [
            new("Musterbau Beispiel GmbH", 56, 32),
            new("Rechnungsnummer: RE-2026-0301", 56, 50),
            new("Rechnungsdatum: 15.12.2026", 56, 68),
        ];

        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < Lefts.Length; column++)
            {
                string text = rows[row][column];

                if (text.Length > 0)
                {
                    bool amount = Rights[column] > 0 && char.IsDigit(text[0]);
                    double left = amount
                        ? Rights[column] - text.Sum(c => c is '.' or ',' ? 2.78 : 5.56)
                        : Lefts[column];
                    page.Add(new PositionedPdfText(text, left, TableTop + (row * RowStep)));
                }
            }
        }

        return page;
    }

    private static void AssertBothLines(InvoiceDetectionResult result)
    {
        Assert.Equal(["Beratung", "Unterlagen"], result.Lines.Select(line => line.Name));
        Assert.Equal(["HUR", "C62"], result.Lines.Select(line => line.UnitCode));
        Assert.Equal([100.00m, 20.00m], result.Lines.Select(line => line.NetUnitPrice));
        Assert.Equal([200.00m, 60.00m], result.Lines.Select(line => line.ExplicitLineTotal));
        Assert.All(result.Lines, line => Assert.Null(line.Description));
    }
}
