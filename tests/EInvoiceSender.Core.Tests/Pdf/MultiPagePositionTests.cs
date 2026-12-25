using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-034-DET-03 – Tabellen über mehrere Seiten.
///
/// Drei Positionen über 200,00, 60,00 und 40,00, verteilt auf zwei Seiten.
/// </summary>
public sealed class MultiPagePositionTests : LayoutDetection
{
    private const double FooterTop = 790;

    private static readonly string[] Header =
        ["Pos.", "Bezeichnung", "Menge", "Einheit", "Einzelpreis", "Gesamtpreis"];

    private static readonly string[] First = ["1", "Beratung", "2", "Std.", "100,00", "200,00"];
    private static readonly string[] Second = ["2", "Unterlagen", "3", "Stk.", "20,00", "60,00"];
    private static readonly string[] Third = ["3", "Ordner", "4", "Stk.", "10,00", "40,00"];

    [Fact]
    public async Task WiederholterKopfSetztDieTabelleFort()
        => AssertThreeLines(await DetectPages(
            Page([Header, First, Second]),
            Page([Header, Third, .. Totals])));

    [Theory]
    [InlineData("Übertrag", "Übertrag")]
    [InlineData("Übertrag:", "Übertrag von Seite 1")]
    [InlineData("Zwischensumme", "Übertrag")]
    [InlineData("Zwischensumme", "Zwischensumme")]
    [InlineData("Seitensumme", "Übertrag")]
    public async Task PassenderÜbertragWirdKeinePosition(string bottom, string top)
        => AssertThreeLines(await DetectPages(
            Page([Header, First, Second, Sum(bottom, "260,00")]),
            Page([Header, Sum(top, "260,00"), Third, .. Totals])));

    [Fact]
    public async Task ÜbertragÜberDemKopfDerFolgeseite()
        => AssertThreeLines(await DetectPages(
            Page([Header, First, Second]),
            Page([Sum("Übertrag", "260,00"), Header, Third, .. Totals])));

    /// <summary>Alle Positionen auf Seite 1, die Summen erst auf Seite 2.</summary>
    [Fact]
    public async Task ÜbertragVorDenSummenAufDerNächstenSeite()
        => AssertThreeLines(await DetectPages(
            Page([Header, First, Second, Third, Sum("Übertrag", "300,00")]),
            Page([Sum("Übertrag", "300,00"), .. Totals])));

    [Fact]
    public async Task DreiSeiten()
        => AssertThreeLines(await DetectPages(
            Page([Header, First, Sum("Übertrag", "200,00")]),
            Page([Header, Sum("Übertrag", "200,00"), Second, Sum("Übertrag", "260,00")]),
            Page([Header, Sum("Übertrag", "260,00"), Third, .. Totals])));

    [Fact]
    public async Task GruppenGehenÜberDenSeitenwechsel()
        => AssertThreeLines(await DetectPages(
            Page([Header, Left("Arbeit"), First, Sum("Summe Arbeit", "200,00"), Left("Material"), Second]),
            Page([Header, Third, Sum("Summe Material", "100,00"), .. Totals])));

    /// <summary>Eine gewöhnliche Fußzeile steht dicht unter der letzten Position.</summary>
    [Fact]
    public async Task FußzeileWirdKeineBeschreibung()
        => AssertThreeLines(await DetectPages(
            Page([Header, First, Second], tableTop: FooterTop - 56, footer: "Seite 1 von 2"),
            Page([Header, Third, .. Totals], footer: "Seite 2 von 2")));

    /// <summary>Die Überschrift der laufenden Gruppe steht auf Seite 2 noch einmal.</summary>
    [Theory]
    [InlineData("Material")]
    [InlineData("Material (Fortsetzung)")]
    public async Task WiederholteÜberschriftWirdKeineBeschreibung(string heading)
        => AssertThreeLines(await DetectPages(
            Page([Header, InDescription("Material"), First, Second]),
            Page([Header, InDescription(heading), Third, Sum("Summe Material", "300,00"), .. Totals])));

    /// <summary>Word trennt eine Tabellenzeile am Seitenende: Der Rest der Beschreibung folgt unter dem Kopf.</summary>
    [Fact]
    public async Task GetrennteBeschreibungWirdZusammengesetzt()
        => Assert.Equal("mit Anlagen", (await DetectPages(
            Page([Header, First, Second]),
            Page([Header, InDescription("mit Anlagen"), Third, .. Totals]))).Lines[1].Description);

    [Fact]
    public async Task HinweisUnterDerErstenSeiteStörtNicht()
        => AssertThreeLines(await DetectPages(
            Page([Header, First, Second], footer: "Bitte beachten Sie auch die nächste Seite."),
            Page([Header, Third, .. Totals])));

    [Theory]
    [InlineData("Übertrag", "250,00")]
    [InlineData("Zwischensumme", "250,00")]
    [InlineData("Übertrag", "")]
    public async Task FalscherÜbertragVerwirftDieTabelle(string label, string amount)
    {
        Assert.Empty((await DetectPages(
            Page([Header, First, Second, Sum(label, amount)]),
            Page([Header, Third, .. Totals]))).Lines);
        Assert.Empty((await DetectPages(
            Page([Header, First, Second]),
            Page([Header, Sum(label, amount), Third, .. Totals]))).Lines);
    }

    [Fact]
    public async Task FalscherÜbertragÜberDemKopfVerwirftDieTabelle()
        => Assert.Empty((await DetectPages(
            Page([Header, First, Second]),
            Page([Sum("Übertrag", "250,00"), Header, Third, .. Totals]))).Lines);

    [Fact]
    public async Task FehlenderKopfVerwirftDieTabelle()
        => Assert.Empty((await DetectPages(
            Page([Header, First, Second]),
            Page([Third, .. Totals]))).Lines);

    [Fact]
    public async Task VerschobenerKopfVerwirftDieTabelle()
        => Assert.Empty((await DetectPages(
            Page([Header, First, Second]),
            Page([Header, Third, .. Totals], shift: 25))).Lines);

    [Fact]
    public async Task SeiteDazwischenVerwirftDieTabelle()
        => Assert.Empty((await DetectPages(
            Page([Header, First, Second]),
            Page([Left("Allgemeine Hinweise")]),
            Page([Header, Third, .. Totals]))).Lines);

    /// <summary>
    /// Die Nummern springen von 1 auf 3. Auch wenn die Summe passt, fehlt am
    /// Seitenende eine Position.
    /// </summary>
    [Fact]
    public async Task LückeInDenNummernVerwirftDieTabelle()
        => Assert.Empty((await DetectPages(
            Page([Header, ["1", "Beratung", "2", "Std.", "130,00", "260,00"], ["2", "Anfahrt", "", "", "inklusive", ""]]),
            Page([Header, Third, .. Totals]))).Lines);

    [Theory]
    [InlineData("Kostenlose Zugabe im Wert von 15,00")]
    [InlineData("Druckseiten zu je 0,335")]
    [InlineData("Druckseiten zu je 0,0125")]
    public async Task UnverstandeneZeileMitBetragAmSeitenendeVerwirftDieTabelle(string text)
        => Assert.Empty((await DetectPages(
            Page([Header, First, Second, Left(text)]),
            Page([Header, Third, .. Totals]))).Lines);

    // --------------------------------------------------------- Hilfsmittel

    private static readonly string[][] Totals =
    [
        Sum("Gesamt Netto", "300,00"), Sum("Umsatzsteuer 19 %", "57,00"), Sum("Gesamtbetrag", "357,00"),
    ];

    private static readonly double[] Lefts = [30, 80, 220, 265, 340, 455];
    private static readonly double[] Rights = [0, 0, 0, 0, 395, 510];

    private Task<InvoiceDetectionResult> DetectPages(params IReadOnlyList<PositionedPdfText>[] pages)
        => Detect(TextPdfBuilder.CreatePositionedPages(pages));

    /// <summary>Eine Seite mit Briefkopf; Zeilen im Abstand von 18 Punkt.</summary>
    private static List<PositionedPdfText> Page(
        string[][] rows, double tableTop = 120, double shift = 0, string footer = "")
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
                    double left = rows[row] == Header || Rights[column] == 0
                        ? Lefts[column]
                        : Rights[column] - text.Sum(c => c is '.' or ',' ? 2.78 : 5.56);
                    page.Add(new PositionedPdfText(text, left + shift, tableTop + (row * 18)));
                }
            }
        }

        if (footer.Length > 0)
        {
            page.Add(new PositionedPdfText(footer, 80, FooterTop));
        }

        return page;
    }

    private static string[] Left(string text) => [text, "", "", "", "", ""];

    private static string[] InDescription(string text) => ["", text, "", "", "", ""];

    private static string[] Sum(string label, string amount) => [label, "", "", "", "", amount];

    private static void AssertThreeLines(InvoiceDetectionResult result)
    {
        Assert.Equal(["Beratung", "Unterlagen", "Ordner"], result.Lines.Select(line => line.Name));
        Assert.All(result.Lines, line => Assert.Null(line.Description));
    }
}
