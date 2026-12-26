using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-070-DET-01 – Kontaktdaten in einer Spalte neben der Tabelle. Zu jeder
/// Bedingung, unter der die Spalte wegfällt, steht hier der Gegenfall.
/// </summary>
public sealed class MarginColumnTests : IDisposable
{
    private const double RightMargin = 555;

    private static readonly string[] Contact =
        ["Elektro", "Eigen", "Hafenstr.", "18055", "Rostock", "Telefon", "0381", "Bank", "DE12", "BIC", "HRB", "1234"];

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    // ------------------------------------------------------------ Lesbar

    /// <summary>
    /// Die Zeilen der Spalte treffen je nach Höhe den Kopf, die Währungszeile
    /// oder eine der beiden Positionen.
    /// </summary>
    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(303)]
    [InlineData(304)]
    [InlineData(305)]
    [InlineData(306)]
    [InlineData(307)]
    public async Task KontaktspalteRechtsStörtNicht(double top)
        => AssertPositions(await Detect(Column(RightMargin, top, Contact)));

    [Fact]
    public async Task KontaktspalteLinksStörtNicht()
        => AssertPositions(await Detect(Column(10, 304, Contact)));

    /// <summary>Beginnt über der Tabelle und endet neben ihr, oder umgekehrt.</summary>
    [Theory]
    [InlineData(262)]
    [InlineData(342)]
    public async Task EsGenügtWennDieSpalteNachEinerSeiteHinausreicht(double top)
        => AssertPositions(await Detect(Column(RightMargin, top, Contact)));

    [Theory]
    [InlineData("Bank", true)]
    [InlineData("12,50", false)]
    public async Task KontaktspalteAufBeidenSeitenDerRechnung(string wordOnSecondPage, bool isRead)
    {
        InvoiceDetectionResult result = await Detect(TextPdfBuilder.CreatePositionedPages(
            [.. Column(RightMargin, 80, Contact), .. Table(120, ("1", "Beratung", "2", "100,00", "200,00"))],
            [
                .. Column(RightMargin, 80, [wordOnSecondPage, .. Contact.Skip(1)]),
                .. Table(120, ("2", "Schulung", "1", "50,00", "50,00")),
                new("Gesamt Netto", 60, 160), new("250,00", 480, 160),
                new("Umsatzsteuer 19 %", 60, 174), new("47,50", 480, 174),
                new("Gesamtbetrag", 60, 188), new("297,50", 480, 188),
                new("Vielen Dank für Ihren Auftrag. Bitte überweisen Sie den Betrag ohne Abzug.", 60, 220),
                new("Die gelieferte Ware bleibt bis zur vollständigen Bezahlung unser Eigentum.", 60, 234),
            ]));

        Assert.Equal(isRead ? ["Beratung", "Schulung"] : [], result.Lines.Select(line => line.Name));
    }

    /// <summary>Dasselbe für den Grund eines Zuschlags unter der Tabelle.</summary>
    [Fact]
    public async Task LangesWortNebenDenSummenGerätNichtInDenGrundEinesZuschlags()
    {
        InvoiceDetectionResult result = await Detect(TextPdfBuilder.CreatePositionedPages(
        [
            .. Table(120, ("1", "Beratung", "2", "100,00", "200,00")),
            new("Zwischensumme", 60, 156), new("200,00", 480, 156),
            new("Versand", 60, 170), new("5,90", 480, 170),
            new("Gesamt Netto", 60, 184), new("205,90", 480, 184),
            new("Umsatzsteuer 19 %", 60, 198), new("39,12", 480, 198),
            new("Gesamtbetrag", 60, 212), new("245,02", 480, 212),
            new("Vielen Dank für Ihren Auftrag. Bitte überweisen Sie den Betrag ohne Abzug.", 60, 240),
            new("Die gelieferte Ware bleibt bis zur vollständigen Bezahlung unser Eigentum.", 60, 254),
            new("El", 10, 96), new("Ha", 10, 108), new("18", 10, 120), new("Te", 10, 129),
            new("03", 10, 147), new("Bank DE", 10, 170), new("BI", 10, 184),
        ]));

        Assert.Equal(["Beratung"], result.Lines.Select(line => line.Name));
        Assert.Equal(["Versand"], result.AllowancesAndCharges.Select(item => item.Reason));
    }

    /// <summary>
    /// Kurze Wörter allein ergäben eine zu schmale Spalte. Das lange Wort
    /// daneben darf nicht in der Beschreibung landen.
    /// </summary>
    [Fact]
    public async Task LangesWortDerLinkenSpalteGerätNichtInDieBeschreibung()
        => AssertPositions(await Detect(
            [.. Column(10, 304, [.. Contact.Select(word => word == "DE12" ? "Bank DE" : word[..2])])]));

    // -------------------------------------------- Könnte zur Tabelle gehören

    /// <summary>
    /// Kontaktdaten, die zufällig neben jeder Position stehen, sehen aus wie
    /// eine Tabellenspalte. Dann bleibt es beim Verwerfen.
    /// </summary>
    [Theory]
    [InlineData(300)]
    [InlineData(308)]
    public async Task TextNebenJederPositionVerwirftDieTabelle(double top)
        => await AssertRejected(Column(RightMargin, top, Contact));

    [Fact]
    public async Task UnbekannteSpalteMitWertInJederZeileVerwirftDieTabelle()
        => await AssertRejected(
            new("Lager", RightMargin, 328), new("Ort", RightMargin, 339), new("Halle", RightMargin, 350),
            new("A1", RightMargin, 364), new("B2", RightMargin, 379), new("Ende", RightMargin, 404));

    [Theory]
    [InlineData("12,50")]
    [InlineData("5%")]
    [InlineData("€")]
    [InlineData("EUR")]
    public async Task SpalteMitBetragVerwirftDieTabelle(string text)
        => await AssertRejected([.. Column(RightMargin, 304, [.. Contact.Take(5), text, .. Contact.Skip(6)])]);

    [Fact]
    public async Task BekannteÜberschriftInDerSpalteVerwirftDieTabelle()
        => await AssertRejected(
            [.. Column(RightMargin, 303, [.. Contact.Take(4), "Rabatt", .. Contact.Skip(5)])]);

    /// <summary>Die Überschrift einer Tabellenspalte kann höher stehen als der übrige Kopf.</summary>
    [Fact]
    public async Task BekannteÜberschriftKnappÜberDemKopfVerwirftDieTabelle()
        => await AssertRejected(
            [.. Column(RightMargin, 303, [.. Contact.Take(3), "Rabatt", .. Contact.Skip(4)])]);

    /// <summary>Nur auf der Höhe der Tabelle; der Block weiter oben zählt nicht dazu.</summary>
    [Fact]
    public async Task SpalteNurNebenDerTabelleVerwirftSie()
        => await AssertRejected(
            new("Block", RightMargin, 280), new("Lager", RightMargin, 339), new("Halle", RightMargin, 356),
            new("A1", RightMargin, 364));

    /// <summary>Ohne eigene Zeile könnten es Bemerkungen zu einzelnen Positionen sein.</summary>
    [Fact]
    public async Task SpalteOhneEigeneZeileVerwirftDieTabelle()
        => await AssertRejected(
            new("Lager", RightMargin, 320), new("Hinweis", RightMargin, 339), new("Restposten", RightMargin, 379));

    [Fact]
    public async Task TextDichtAmLetztenBetragVerwirftDieTabelle()
        => await AssertRejected([.. Column(546, 304, Contact)]);

    [Fact]
    public async Task TextZwischenDenSpaltenVerwirftDieTabelle()
        => await AssertRejected([.. Column(350, 304, Contact)]);

    [Fact]
    public async Task RechenprobeGiltAuchOhneDieSpalte()
        => Assert.Empty((await Detect(new OfficeInvoicePdf
        {
            FirstLineTotal = "250,00",
            Additional = Column(RightMargin, 304, Contact),
        }.Create())).Lines);

    public void Dispose()
    {
        foreach (string file in _temporaryFiles)
        {
            File.Delete(file);
        }
    }

    private static PositionedPdfText[] Column(double left, double top, string[] words)
        => [.. words.Select((word, index) => new PositionedPdfText(word, left, top + (index * 9)))];

    private static PositionedPdfText[] Table(
        double top, (string Number, string Name, string Quantity, string Price, string Total) row)
        =>
        [
            new("Pos", 60, top), new("Bezeichnung", 100, top), new("Menge", 280, top),
            new("Einzelpreis", 360, top), new("Gesamtpreis", 470, top),
            new(row.Number, 60, top + 18), new(row.Name, 100, top + 18), new(row.Quantity, 290, top + 18),
            new(row.Price, 370, top + 18), new(row.Total, 480, top + 18),
        ];

    private static void AssertPositions(InvoiceDetectionResult result)
    {
        Assert.Equal(
            ["Netzwerkkabel Kategorie 7", "Tastatur mit Zubehör"],
            result.Lines.Select(line => line.Name));
        Assert.All(result.Lines, line => Assert.Null(line.Description));
        Assert.Equal([120.00m, 60.00m], result.Lines.Select(line => line.NetUnitPrice));
    }

    private async Task AssertRejected(params PositionedPdfText[] additional)
        => Assert.Empty((await Detect(additional)).Lines);

    private Task<InvoiceDetectionResult> Detect(PositionedPdfText[] additional)
        => Detect(new OfficeInvoicePdf { Additional = additional }.Create());

    private async Task<InvoiceDetectionResult> Detect(byte[] pdf)
    {
        string path = TestPdfFactory.WriteToTempFile(pdf);
        _temporaryFiles.Add(path);

        return await _detector.DetectAsync(path, null, TestContext.Current.CancellationToken);
    }
}
