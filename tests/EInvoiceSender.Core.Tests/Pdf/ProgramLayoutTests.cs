using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-033-DET-02 – Beschriftungen anderer Rechnungsprogramme.
///
/// Jede Seite weicht in genau einem Punkt vom Standardaufbau ab. So zeigt ein
/// roter Fall sofort, welche Beschriftung nicht verstanden wird. Alle Seiten
/// sind synthetisch; die Aufbauten von WISO, der IHK und einer verbreiteten
/// Excel-Vorlage sind nur mit ihren Spaltennamen nachgebildet.
/// </summary>
public sealed class ProgramLayoutTests : IDisposable
{
    private static readonly string[] Intro =
        ["Rechnungsnummer: RE-2026-0301", "Rechnungsdatum: 15.12.2026", "Leistungsdatum: 14.12.2026"];

    private static readonly (string Label, string Amount)[] Totals =
        [("Gesamt Netto", "260,00 EUR"), ("Umsatzsteuer 19 %", "49,40 EUR"), ("Gesamtbetrag", "309,40 EUR")];

    private static readonly string[][] SixCells =
        [["1", "Beratung", "2", "Std.", "100,00", "200,00"], ["2", "Unterlagen", "3", "Stk.", "20,00", "60,00"]];

    private static readonly string[][] FiveCells =
        [["1", "Beratung", "2", "100,00", "200,00"], ["2", "Unterlagen", "3", "20,00", "60,00"]];

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    // ------------------------------------------------------- Tabellenkopf

    [Theory]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos.", "Beschreibung / Leistung", "Einheit", "Einzelpreis netto (€)", "Gesamt netto (€)")]
    [InlineData("Pos.", "Beschreibung/Leistung", "Einheit", "Einzelpreis netto", "Gesamtpreis netto")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis (EUR)", "Gesamtpreis (EUR)")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis in EUR", "Gesamt in €")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis/€", "Gesamt/€")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis / €", "Gesamt / EUR")]
    [InlineData("Nr.", "Bezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos.", "Artikel", "Einheit", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos.", "Artikelbezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos.", "Leistungsbeschreibung", "Einheit", "Einzelpreis", "Summe")]
    [InlineData("Pos.", "Bezeichnung", "ME", "E-Preis", "G-Preis")]
    public async Task BeschriftungAndererProgrammeWirdVerstanden(
        string number, string description, string unit, string price, string total)
        => AssertStandardLines(await DetectTable(
            SixColumns(number, description, unit, price, total), SixCells));

    /// <summary>„Stunden“ nennt Menge und Einheit in einem Wort.</summary>
    [Fact]
    public async Task StundenspalteLiefertDieEinheitStunde()
    {
        InvoiceDetectionResult result = await DetectTable(
            FiveColumns("Leistung", "Stunden", "Stundensatz", "Betrag"), FiveCells);

        Assert.Equal(["HUR", "HUR"], result.Lines.Select(line => line.UnitCode));
        Assert.Equal([100.00m, 20.00m], result.Lines.Select(line => line.NetUnitPrice));
    }

    /// <summary>Der Aufbau von WISO MeinBüro ohne Gruppen.</summary>
    [Fact]
    public async Task ArtikelnummerZwischenEinheitUndBezeichnungIstErlaubt()
        => AssertStandardLines(await DetectTable(
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Anzahl", 65),
                TableColumn.Text("Einheit", 115), TableColumn.Text("Artikelnr.", 165),
                TableColumn.Text("Bezeichnung", 235),
                TableColumn.Money("Einzelpreis", 390, 440), TableColumn.Money("Gesamtpreis", 480, 535),
            ],
            [
                ["1", "2", "Std.", "MK-1", "Beratung", "100,00 €", "200,00 €"],
                ["2", "3", "Stk.", "MK-2", "Unterlagen", "20,00 €", "60,00 €"],
            ]));

    [Fact]
    public async Task SteuerspalteMitPunktBleibtErkannt()
    {
        InvoiceDetectionResult result = await DetectTable(
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75),
                TableColumn.Text("Menge", 270), TableColumn.Money("Einzelpreis", 330, 380),
                TableColumn.Text("USt.", 420), TableColumn.Money("Gesamtpreis", 480, 535),
            ],
            [
                ["1", "Beratung", "2", "100,00", "19 %", "200,00"],
                ["2", "Unterlagen", "3", "20,00", "19 %", "60,00"],
            ]);

        Assert.Equal(2, result.Lines.Count);
    }

    /// <summary>
    /// Die Gegenproben: Ein bekanntes Wort an falscher Stelle, eine fremde
    /// Währung oder ein Zusatz ohne Bedeutung verwirft die Tabelle weiterhin.
    /// </summary>
    [Theory]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis (USD)", "Gesamtpreis (USD)")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis/$", "Gesamt/$")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis in CHF", "Gesamtpreis")]
    [InlineData("Pos.", "Bezeichnung (€)", "Einheit", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos.", "Bezeichnung", "Einheit (EUR)", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos. Nr.", "Artikel", "Einheit", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos.", "Artikel Bezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis brutto", "Gesamtpreis")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Summe brutto")]
    [InlineData("Pos.", "Bezeichnung", "Einheit", "Stundensatz", "Summe Betrag")]
    public async Task UnklareBeschriftungVerwirftDieTabelleWeiterhin(
        string number, string description, string unit, string price, string total)
        => Assert.Empty((await DetectTable(
            SixColumns(number, description, unit, price, total), SixCells)).Lines);

    /// <summary>Zwei Einheiten für dieselbe Zeile sind ein Widerspruch.</summary>
    [Fact]
    public async Task StundenspalteNebenEinheitsspalteWirdVerworfen()
    {
        TableColumn[] columns = SixColumns("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Gesamt");
        columns[2] = TableColumn.Text("Stunden", columns[2].HeaderLeft);

        Assert.Empty((await DetectTable(columns, SixCells)).Lines);
    }

    [Fact]
    public async Task AndereEinheitInDerStundenspalteWirdVerworfen()
        => Assert.Empty((await DetectTable(
            FiveColumns("Leistung", "Stunden", "Stundensatz", "Betrag"),
            [["1", "Beratung", "2 Stk", "100,00", "200,00"], ["2", "Unterlagen", "3", "20,00", "60,00"]])).Lines);

    [Fact]
    public async Task RabattspalteWirdWeiterhinVerworfen()
        => Assert.Empty((await DetectTable(
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75),
                TableColumn.Text("Menge", 270), TableColumn.Money("Einzelpreis", 330, 380),
                TableColumn.Text("Rabatt", 420), TableColumn.Money("Gesamtpreis", 480, 535),
            ],
            [
                ["1", "Beratung", "2", "125,00", "20 %", "200,00"],
                ["2", "Unterlagen", "3", "20,00", "0 %", "60,00"],
            ])).Lines);

    /// <summary>
    /// „Netto“ mit deutlichem Abstand ist eine eigene Spalte und kein Zusatz
    /// zum Einzelpreis.
    /// </summary>
    [Fact]
    public async Task NettoAlsEigeneSpalteBleibtDieGesamtspalte()
    {
        InvoiceDetectionResult result = await DetectTable(
            SixColumns("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Netto"), SixCells);

        Assert.Equal([200.00m, 60.00m], result.Lines.Select(line => line.ExplicitLineTotal));
    }

    // ------------------------------------------------------------- Summen

    [Theory]
    [InlineData("Summe", "Mehrwertsteuer 19 %", "Gesamtbetrag")]
    [InlineData("Nettosumme", "zzgl. 19 % USt.", "Rechnungsbetrag")]
    [InlineData("Nettobetrag", "USt 19 %", "Bruttobetrag")]
    [InlineData("Zwischensumme (netto)", "Umsatzsteuer 19 %", "Endsumme")]
    [InlineData("Summe", "Mehrwertsteuer 19% auf 260,00 € netto", "Gesamtbetrag")]
    [InlineData("Summe:", "zzgl. 19 % USt", "Endsumme")]
    public async Task SummenbeschriftungAndererProgrammeWirdVerstanden(
        string net, string tax, string gross)
    {
        InvoiceDetectionResult result = await DetectTotals(
            (net, "260,00 €"), (tax, "49,40 €"), (gross, "309,40 €"));

        Assert.Equal(260.00m, result.Totals.Net?.Value);
        Assert.Equal(49.40m, result.Totals.Tax?.Value);
        Assert.Equal(309.40m, result.Totals.Gross?.Value);
        AssertStandardLines(result);
    }

    /// <summary>„Summe“ allein sagt nicht, ob Netto oder Brutto gemeint ist.</summary>
    [Fact]
    public async Task SummeOhneAufgehendeRechnungIstKeinNettobetrag()
    {
        InvoiceDetectionResult gross = await DetectTotals(
            ("Summe", "309,40 €"), ("darin Umsatzsteuer 19 %", "49,40 €"), ("Gesamtbetrag", "309,40 €"));
        InvoiceDetectionResult alone = await DetectTotals(("Summe", "260,00 €"));

        Assert.Null(gross.Totals.Net);
        Assert.Null(alone.Totals.Net);
        Assert.Empty(alone.Lines);
    }

    /// <summary>„USt“ zählt nur, wenn die Summen damit aufgehen.</summary>
    [Theory]
    [InlineData("Leistungen August")]
    [InlineData("Summe inkl. USt")]
    [InlineData("Preis ohne USt")]
    [InlineData("USt-IdNr. DE123456789, Kaution")]
    public async Task UStInAnderemZusammenhangIstKeinSteuerbetrag(string label)
        => Assert.Null((await DetectTotals((label, "49,40 €"))).Totals.Tax);

    /// <summary>
    /// Eine Leistung, die „USt“ im Namen trägt, ist kein Steuerbetrag – auch
    /// wenn das Dokument sonst keine Umsatzsteuer nennt.
    /// </summary>
    [Fact]
    public async Task LeistungMitUStImNamenIstKeinSteuerbetrag()
    {
        InvoiceDetectionResult result = await DetectPage(
            SixColumns("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis"),
            [["1", "Voranmeldung USt", "2", "Std.", "60,00", "120,00"]],
            [("Rechnungsbetrag", "120,00 €")], []);

        Assert.Null(result.Totals.Tax);
    }

    /// <summary>Eine bekannte Beschriftung behält Vorrang vor den neuen.</summary>
    [Fact]
    public async Task VorhandeneBeschriftungenHabenVorrang()
    {
        InvoiceDetectionResult result = await DetectTotals(
            ("Gesamt Netto", "260,00 €"), ("Umsatzsteuer 19 %", "49,40 €"),
            ("Gesamtbetrag", "309,40 €"), ("Endsumme", "500,00 €"), ("USt alt", "10,00 €"));

        Assert.Equal(49.40m, result.Totals.Tax?.Value);
        Assert.Equal(309.40m, result.Totals.Gross?.Value);
    }

    // ------------------------------------------------------------- Skonto

    [Theory]
    [InlineData("14 Tage ./. 2% Skonto Zahlungsbetrag 303,21 € bis zum 29.12.2026 oder")]
    [InlineData("Bei Zahlung bis zum 22.12.2026 gewähren wir 2 % Skonto, Zahlbetrag 303,21 €.")]
    [InlineData("Gesamtbetrag abzüglich 2 % Skonto: 303,21 €")]
    public async Task BetragNachSkontoIstWederZahlbetragNochGesamtbetrag(string note)
    {
        InvoiceDetectionResult result = await DetectPage(
            SixColumns("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis"), SixCells, Totals, [note]);

        Assert.Null(result.Totals.Payable);
        Assert.Equal(309.40m, result.Totals.Gross?.Value);
        AssertStandardLines(result);
    }

    [Fact]
    public async Task ZahlbetragOhneSkontoBleibtErkannt()
    {
        InvoiceDetectionResult result = await DetectPage(
            SixColumns("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis"), SixCells,
            [.. Totals, ("Zahlbetrag", "309,40 EUR")], []);

        Assert.Equal(309.40m, result.Totals.Payable?.Value);
    }

    // --------------------------------------------------------- Hilfsmittel

    private static TableColumn[] SixColumns(
        string number, string description, string unit, string price, string total)
        =>
        [
            TableColumn.Text(number, 30), TableColumn.Text(description, 80),
            TableColumn.Text("Menge", 200), TableColumn.Text(unit, 245),
            TableColumn.Money(price, 330, 385), TableColumn.Money(total, 455, 510),
        ];

    private static TableColumn[] FiveColumns(
        string description, string quantity, string price, string total)
        =>
        [
            TableColumn.Text("Pos.", 30), TableColumn.Text(description, 80),
            TableColumn.Text(quantity, 250), TableColumn.Money(price, 330, 385),
            TableColumn.Money(total, 455, 510),
        ];

    private static void AssertStandardLines(InvoiceDetectionResult result)
    {
        Assert.Equal(["Beratung", "Unterlagen"], result.Lines.Select(line => line.Name));
        Assert.Equal([2m, 3m], result.Lines.Select(line => line.Quantity));
        Assert.Equal(["HUR", "C62"], result.Lines.Select(line => line.UnitCode));
        Assert.Equal([100.00m, 20.00m], result.Lines.Select(line => line.NetUnitPrice));
        Assert.All(result.Lines, line => Assert.Equal(19m, line.VatRate));
    }

    private Task<InvoiceDetectionResult> DetectTable(
        IReadOnlyList<TableColumn> columns, IReadOnlyList<IReadOnlyList<string>> rows)
        => DetectPage(columns, rows, Totals, []);

    private Task<InvoiceDetectionResult> DetectTotals(params (string Label, string Amount)[] totals)
        => DetectPage(
            SixColumns("Pos.", "Bezeichnung", "Einheit", "Einzelpreis", "Gesamtpreis"), SixCells, totals, []);

    private async Task<InvoiceDetectionResult> DetectPage(
        IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<(string Label, string Amount)> totals,
        IReadOnlyList<string> notes)
    {
        string path = TestPdfFactory.WriteToTempFile(
            LayoutTablePdf.CreateInvoice(Intro, columns, rows, totals, notes));
        _temporaryFiles.Add(path);

        return await _detector.DetectAsync(path, null, TestContext.Current.CancellationToken);
    }

    public void Dispose()
    {
        foreach (string path in _temporaryFiles.Where(File.Exists))
        {
            File.Delete(path);
        }
    }
}
