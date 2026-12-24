using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-034-DET-02 – Gruppen und Zwischensummen.
///
/// Zwei Gruppen mit zusammen drei Positionen: 200,00 und 60,00 + 40,00.
/// </summary>
public sealed class GroupedPositionTests : LayoutDetection
{
    private static readonly string[] First = ["1", "Beratung", "2", "Std.", "100,00", "200,00"];
    private static readonly string[] Second = ["2", "Unterlagen", "3", "Stk.", "20,00", "60,00"];
    private static readonly string[] Third = ["3", "Ordner", "4", "Stk.", "10,00", "40,00"];

    /// <summary>Der Aufbau von WISO MeinBüro: Die Zwischensumme heißt wie die Gruppe.</summary>
    [Fact]
    public async Task ZwischensummeMitDemNamenDerGruppe()
        => AssertThreeLines(await DetectRows(
            Left("Dienstleistung"), First, Sum("Dienstleistung", "200,00 €"),
            Left("Material"), Second, Third, Sum("Material", "100,00 €")));

    [Theory]
    [InlineData("Zwischensumme")]
    [InlineData("Summe")]
    [InlineData("Summe Titel 1")]
    [InlineData("Zwischensumme:")]
    [InlineData("Gruppensumme")]
    [InlineData("Teilsumme")]
    public async Task ZwischensummeMitEigenerBeschriftung(string label)
        => AssertThreeLines(await DetectRows(
            Left("Titel 1"), First, Sum(label, "200,00"),
            Left("Titel 2"), Second, Third, Sum("Summe Titel 2", "100,00")));

    [Fact]
    public async Task ÜberschriftInDerBezeichnungsspalteWirdKeineBeschreibung()
        => AssertThreeLines(await DetectRows(
            InDescription("Dienstleistung"), First, Sum("Zwischensumme", "200,00"),
            InDescription("Material"), Second, Third, Sum("Summe Material", "100,00")));

    [Fact]
    public async Task ZwischensummeOhneÜberschrift()
        => AssertThreeLines(await DetectRows(First, Sum("Zwischensumme", "200,00"), Second, Third));

    /// <summary>
    /// Heißt auch die Nettosumme nur „Summe“, dürfen die Zwischensummen sie
    /// nicht verdecken.
    /// </summary>
    [Fact]
    public async Task ZwischensummenVerdeckenDieNettosummeNicht()
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            ["Rechnungsnummer: RE-2026-0301", "Rechnungsdatum: 15.12.2026"],
            Columns,
            [First, Sum("Zwischensumme", "200,00"), Second, Third, Sum("Zwischensumme Material", "100,00")],
            [("Summe", "300,00"), ("Mehrwertsteuer 19 %", "57,00"), ("Gesamtbetrag", "357,00")],
            []));

        Assert.Equal(300.00m, result.Totals.Net?.Value);
        AssertThreeLines(result);
    }

    [Fact]
    public async Task FalscheZwischensummeVerwirftDieTabelle()
        => Assert.Empty((await DetectRows(
            Left("Dienstleistung"), First, Sum("Dienstleistung", "210,00"),
            Left("Material"), Second, Third, Sum("Material", "100,00"))).Lines);

    [Fact]
    public async Task ÜberschriftOhneZwischensummeVerwirftDieTabelle()
        => Assert.Empty((await DetectRows(Left("Dienstleistung"), First, Second, Third)).Lines);

    [Fact]
    public async Task LetzteGruppeOhneZwischensummeVerwirftDieTabelle()
        => Assert.Empty((await DetectRows(
            Left("Dienstleistung"), First, Sum("Dienstleistung", "200,00"),
            Left("Material"), Second, Third)).Lines);

    /// <summary>
    /// Ein Betrag ohne Menge und Preis kann eine Position sein, die nicht
    /// verstanden wurde. Dass er zufällig passt, macht ihn nicht zur Summe.
    /// </summary>
    [Fact]
    public async Task UnbekannteZeileMitPassendemBetragVerwirftDieTabelle()
        => Assert.Empty((await DetectRows(First, Sum("Anfahrt", "200,00"), Second, Third)).Lines);

    [Fact]
    public async Task ÜberschriftMitBetragVerwirftDieTabelle()
        => Assert.Empty((await DetectRows(
            Left("Pauschale 50,00"), First, Sum("Zwischensumme", "200,00"), Second, Third)).Lines);

    [Fact]
    public async Task GruppeOhnePositionVerwirftDieTabelle()
        => Assert.Empty((await DetectRows(
            Left("Leer"), Sum("Leer", "0,00"), First, Second, Third)).Lines);

    private static readonly TableColumn[] Columns =
    [
        TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
        TableColumn.Text("Menge", 220), TableColumn.Text("Einheit", 265),
        TableColumn.Money("Einzelpreis", 340, 395), TableColumn.Money("Gesamtpreis", 455, 510),
    ];

    private Task<InvoiceDetectionResult> DetectRows(params string[][] rows)
        => DetectTable(Columns, rows, "300,00 EUR", "57,00 EUR", "357,00 EUR");

    private static string[] Left(string text) => [text, "", "", "", "", ""];

    private static string[] InDescription(string text) => ["", text, "", "", "", ""];

    private static string[] Sum(string label, string amount) => [label, "", "", "", "", amount];

    private static void AssertThreeLines(InvoiceDetectionResult result)
    {
        Assert.Equal(["Beratung", "Unterlagen", "Ordner"], result.Lines.Select(line => line.Name));
        Assert.All(result.Lines, line => Assert.Null(line.Description));
    }
}
