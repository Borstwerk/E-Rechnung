using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-050-DET-01 – Storno, Korrektur und Gutschrift aus der PDF.
///
/// Die Überschrift und das Vorzeichen müssen zusammenpassen. Alles andere
/// führt zu keiner Auswahl, nie zu einer falschen.
/// </summary>
public sealed class InvoiceKindDetectionTests : LayoutDetection
{
    private static readonly DateOnly OwnDate = new(2026, 12, 15);
    private static readonly DateOnly OtherDate = new(2026, 12, 1);

    private static readonly string[] Numbered = ["Rechnungsnummer: XX-0007", "Rechnungsdatum: 15.12.2026"];

    [Theory]
    [InlineData("Stornorechnung")]
    [InlineData("STORNORECHNUNG")]
    [InlineData("Storno-Rechnung")]
    [InlineData("Storno Rechnung")]
    [InlineData("Storno")]
    [InlineData("Teilstorno")]
    [InlineData("Stornierung")]
    [InlineData("Rechnungsstorno")]
    [InlineData("Rechnungskorrektur")]
    [InlineData("Korrekturrechnung")]
    [InlineData("Rechnungsberichtigung")]
    [InlineData("Korrigierte Rechnung")]
    [InlineData("Belegart: Storno")]
    [InlineData("Storno-Nr. ST-0007")]
    [InlineData("Stornorechnung ST-0007 vom 15.12.2026")]
    [InlineData("Stornorechnung zu Rechnung RE-0301 vom 01.12.2026")]
    public async Task StornoMitMinusWirdVorgeschlagen(string heading)
    {
        InvoiceDetectionResult result = await DetectWith([heading, .. Numbered], isNegative: true);

        Assert.Equal(InvoiceKind.Cancellation, result.Kind?.Value);
        Assert.Equal(DetectionConfidence.Medium, result.Kind?.Confidence);
        Assert.False(result.IsKindUnclear);
        Assert.Equal(
            (-200.00m, -38.00m, -238.00m),
            (result.Totals.Net?.Value, result.Totals.Tax?.Value, result.Totals.Gross?.Value));
        DetectedInvoiceLine line = Assert.Single(result.Lines);
        Assert.Equal((-2m, 100.00m), (line.Quantity, line.NetUnitPrice));
    }

    [Theory]
    [InlineData("Gutschrift")]
    [InlineData("GUTSCHRIFT")]
    [InlineData("Gutschrift Nr. GS-0007")]
    [InlineData("Gutschrift-Nr.: GS-0007")]
    [InlineData("Gutschriftsnummer: GS-0007")]
    [InlineData("Rechnungsgutschrift")]
    [InlineData("Kaufmännische Gutschrift")]
    [InlineData("Gutschrift zur Rechnung RE-0301 vom 01.12.2026")]
    public async Task GutschriftMitPlusWirdVorgeschlagen(string heading)
    {
        InvoiceDetectionResult result = await DetectWith([heading, .. Numbered], isNegative: false);

        Assert.Equal(InvoiceKind.CreditNote, result.Kind?.Value);
        Assert.False(result.IsKindUnclear);
        Assert.Equal(2m, Assert.Single(result.Lines).Quantity);
    }

    /// <summary>
    /// Passen Überschrift und Beträge nicht zusammen, darf keine Erstattung
    /// unbemerkt zur Forderung werden.
    /// </summary>
    [Theory]
    [InlineData("Stornorechnung", false)]
    [InlineData("Rechnungskorrektur", false)]
    [InlineData("Korrigierte Rechnung", false)]
    [InlineData("Gutschrift", true)]
    [InlineData("Gutschrift|Storno zu Rechnung RE-0301", false)]
    [InlineData("Gutschrift|Storno zu Rechnung RE-0301", true)]
    public async Task UnklareArtMussDerAnwenderWählen(string headings, bool isNegative)
    {
        InvoiceDetectionResult result = await DetectWith([.. headings.Split('|'), .. Numbered], isNegative);

        Assert.Null(result.Kind);
        Assert.True(result.IsKindUnclear);

        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, result);

        Assert.Null(draft.Kind);
        Assert.Equal(FieldOrigin.Default, draft.OriginOf(nameof(draft.Kind)));
        Assert.Contains("wählen Sie die Art der Rechnung", PrefillNotice.Describe(summary), StringComparison.Ordinal);
        Assert.Contains(
            DetectionOverview.Describe(result),
            entry => entry is { Kind: DetectionEntryKind.Missing, Label: "Rechnungsart" });
        Assert.Contains(draft.TryBuildInvoice(out _).Findings, finding => finding.RuleId == "APP-EDT-040");
    }

    [Theory]
    [InlineData("Gutschrift auf Ihr Konto")]
    [InlineData("Die Gutschrift erfolgt nach Eingang")]
    [InlineData("Wir verrechnen die Gutschrift Nr. GS-0001")]
    [InlineData("Storno nur bis 14 Tage vor Beginn")]
    [InlineData("Gutscheine und Rabatte")]
    [InlineData("Abschlagsrechnung")]
    [InlineData("Schlussrechnung")]
    [InlineData("Rechnung")]
    public async Task AndereTexteÄndernNichts(string text)
    {
        InvoiceDetectionResult result = await DetectWith([text, .. Numbered], isNegative: false);

        AssertOrdinary(result);
        Assert.Equal("XX-0007", result.InvoiceNumber?.Value);
        Assert.Single(result.Lines);
    }

    [Theory]
    [InlineData("Gutschrift")]
    [InlineData("Storno")]
    public async Task EinePositionIstKeineÜberschrift(string name)
        => AssertOrdinary(await DetectWith(Numbered, isNegative: false, name));

    [Theory]
    [InlineData("Widerruf")]
    [InlineData("Storno")]
    [InlineData("Gutschrift")]
    [InlineData("Stornierung")]
    public async Task GeschäftsbedingungenUnterDerTabelleZählenNicht(string note)
        => AssertOrdinary(await DetectWith(Numbered, isNegative: false, notes: [note, "Es gilt unsere Regelung."]));

    /// <summary>Ohne Überschrift bleibt es dabei: Ein Minus wird nicht gelesen.</summary>
    [Fact]
    public async Task MinusbeträgeOhneÜberschriftWerdenNichtÜbernommen()
    {
        InvoiceDetectionResult result = await DetectWith(Numbered, isNegative: true);

        AssertOrdinary(result);
        Assert.Empty(result.Lines);
    }

    [Theory]
    [InlineData("Storno zu Rechnung RE-0301 vom 01.12.2026")]
    [InlineData("zur Rechnung Nr. RE-0301 vom 01.12.2026")]
    [InlineData("Zu Rechnungsnummer: RE-0301 vom 01.12.2026")]
    [InlineData("Originalrechnung: RE-0301 vom 01.12.2026")]
    [InlineData("Ursprüngliche Rechnung: RE-0301, vom 01.12.2026")]
    [InlineData("Stornierte Rechnung RE-0301 vom 01.12.2026")]
    [InlineData("Bezug: Rechnung RE-0301 vom 01.12.2026")]
    [InlineData("Hiermit stornieren wir die Rechnung RE-0301 vom 01.12.2026.")]
    [InlineData("Storno zu RE-0301 vom 01.12.2026")]
    [InlineData("zur Rechnung vom 01.12.2026, Nr. RE-0301")]
    public async Task UrsprünglicheRechnungWirdGelesen(string reference)
    {
        InvoiceDetectionResult result = await DetectWith(
            ["Stornorechnung", .. Numbered, reference], isNegative: true);

        Assert.Equal(("RE-0301", OtherDate), (result.PrecedingInvoiceNumber?.Value, result.PrecedingInvoiceDate?.Value));
        Assert.Equal(("XX-0007", OwnDate), (result.InvoiceNumber?.Value, result.IssueDate?.Value));

        InvoiceDraft draft = Prefilled(result);
        Assert.Equal(
            (InvoiceKind.Cancellation, "XX-0007", "RE-0301", OtherDate),
            (draft.Kind, draft.InvoiceNumber, draft.PrecedingInvoiceNumber, draft.PrecedingInvoiceDate));
    }

    [Fact]
    public async Task ReihenfolgeDerNummernIstEgal()
    {
        InvoiceDetectionResult result = await DetectWith(
            ["Gutschrift", "zur Rechnung RE-0301 vom 01.12.2026", .. Numbered], isNegative: false);

        Assert.Equal(("XX-0007", "RE-0301"), (result.InvoiceNumber?.Value, result.PrecedingInvoiceNumber?.Value));
        Assert.Equal((OwnDate, OtherDate), (result.IssueDate?.Value, result.PrecedingInvoiceDate?.Value));
    }

    /// <summary>„Gutschrift Nr.“ ist die eigene Nummer, „Rechnungsnummer“ daneben die alte.</summary>
    [Fact]
    public async Task RechnungsnummerNebenEigenerNummerMeintDieAlteRechnung()
    {
        InvoiceDetectionResult result = await DetectWith(
            [
                "Gutschrift Nr. GS-0007", "Gutschriftdatum: 15.12.2026",
                "Rechnungsnummer: RE-0301", "Rechnungsdatum: 01.12.2026",
            ],
            isNegative: false);

        Assert.Equal(("GS-0007", OwnDate), (result.InvoiceNumber?.Value, result.IssueDate?.Value));
        Assert.Equal(("RE-0301", OtherDate), (result.PrecedingInvoiceNumber?.Value, result.PrecedingInvoiceDate?.Value));
        Assert.Equal(DetectionConfidence.Medium, result.PrecedingInvoiceNumber?.Confidence);
        Assert.Equal(DetectionConfidence.Medium, result.PrecedingInvoiceDate?.Confidence);
    }

    [Fact]
    public async Task DieAlteNummerWirdNieZurEigenen()
    {
        InvoiceDetectionResult result = await DetectWith(
            ["Stornorechnung", "zu Rechnung Nr. RE-0301 vom 01.12.2026"], isNegative: true);

        Assert.Null(result.InvoiceNumber);
        Assert.Null(result.IssueDate);
        Assert.Equal("RE-0301", result.PrecedingInvoiceNumber?.Value);
    }

    /// <summary>Manche Programme drucken auf dem Storno nur die Nummer der alten Rechnung.</summary>
    [Fact]
    public async Task DieselbeNummerAnZweiStellenIstDieAlte()
    {
        InvoiceDetectionResult result = await DetectWith(
            ["Stornorechnung", "Rechnungsnummer: RE-0301", "Storno zu Rechnung RE-0301"], isNegative: true);

        Assert.Null(result.InvoiceNumber);
        Assert.Equal("RE-0301", result.PrecedingInvoiceNumber?.Value);
    }

    /// <summary>Ohne Verweis kann eine „Rechnungsnummer“ auch die alte sein.</summary>
    [Fact]
    public async Task EigeneNummerOhneVerweisIstZuPrüfen()
    {
        InvoiceDetectionResult result = await DetectWith(["Stornorechnung", .. Numbered], isNegative: true);

        Assert.Equal(("XX-0007", DetectionConfidence.Medium), (result.InvoiceNumber?.Value, result.InvoiceNumber?.Confidence));
        Assert.Null(result.PrecedingInvoiceNumber);
    }

    /// <summary>Hier sagt der Text nicht, wessen Nummer gemeint ist.</summary>
    [Theory]
    [InlineData("Korrigierte Rechnung RE-0301")]
    [InlineData("Storno Rechnung RE-0301")]
    public async Task UneindeutigeNummerBleibtLeer(string heading)
    {
        InvoiceDetectionResult result = await DetectWith([heading], isNegative: true);

        Assert.Equal(InvoiceKind.Cancellation, result.Kind?.Value);
        Assert.Null(result.InvoiceNumber);
        Assert.Null(result.PrecedingInvoiceNumber);
    }

    [Theory]
    [InlineData("zu Auftrag AB-4711 vom 01.12.2026")]
    [InlineData("zu Lieferschein LS-4711 vom 01.12.2026")]
    [InlineData("Kundennummer 4711")]
    [InlineData("zu Rechnung RE-0301|zu Rechnung RE-0302")]
    public async Task AndereVerweiseSindKeineRechnung(string references)
    {
        InvoiceDetectionResult result = await DetectWith(
            ["Stornorechnung", .. Numbered, .. references.Split('|')], isNegative: true);

        Assert.Null(result.PrecedingInvoiceNumber);
        Assert.Null(result.PrecedingInvoiceDate);
        Assert.Equal("XX-0007", result.InvoiceNumber?.Value);
    }

    [Theory]
    [InlineData("-2", "-200,00", "-200,00 EUR", "-38,00 EUR", "-238,00 EUR")]
    [InlineData("–2", "–200,00", "–200,00 €", "–38,00 €", "–238,00 €")]
    [InlineData("-2", "-200,00", "EUR -200,00", "EUR -38,00", "EUR -238,00")]
    [InlineData("-2", "- 200,00", "- 200,00 €", "- 38,00 €", "- 238,00 €")]
    [InlineData("2-", "200,00-", "200,00-", "38,00-", "238,00-")]
    public async Task SchreibweisenFürMinus(string quantity, string total, string net, string tax, string gross)
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            ["Stornorechnung", .. Numbered], Columns(), [["1", "Beratung", quantity, "100,00", total]],
            [("Gesamt Netto", net), ("Umsatzsteuer 19 %", tax), ("Gesamtbetrag", gross)], []));

        Assert.Equal(-2m, Assert.Single(result.Lines).Quantity);
        Assert.Equal(-238.00m, result.Totals.Gross?.Value);
    }

    /// <summary>Das echte Minuszeichen fehlt der Schrift der Testseiten.</summary>
    [Theory]
    [InlineData("−200,00", true, "200,00")]
    [InlineData("-EUR 200,00", true, "EUR 200,00")]
    [InlineData("200,00 €-", true, "200,00 €")]
    [InlineData("200,00", false, "200,00")]
    [InlineData("-", false, "-")]
    [InlineData("-a", false, "-a")]
    public void MinusWirdAbgetrennt(string text, bool isNegative, string rest)
    {
        Assert.Equal((rest, isNegative), (DetectionParsers.WithoutMinus(text, out bool found), found));
    }

    /// <summary>Eine Teilkorrektur nimmt etwas zurück und berechnet anderes neu.</summary>
    [Fact]
    public async Task PlusUndMinusInEinerRechnung()
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            ["Rechnungskorrektur", .. Numbered], Columns(),
            [["1", "Beratung alt", "-2", "100,00", "-200,00"], ["2", "Beratung neu", "1", "100,00", "100,00"]],
            [("Gesamt Netto", "-100,00"), ("Umsatzsteuer 19 %", "-19,00"), ("Gesamtbetrag", "-119,00")], []));

        Assert.Equal([-2m, 1m], result.Lines.Select(line => line.Quantity));
        Assert.Equal(InvoiceKind.Cancellation, result.Kind?.Value);
        Assert.Equal(-119.00m, Calculate(Prefilled(result))?.GrandTotal);
    }

    [Fact]
    public async Task FalscheRechnungMitMinusWirdVerworfen()
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            ["Stornorechnung", .. Numbered], Columns(), [["1", "Beratung", "-2", "100,00", "200,00"]],
            [("Gesamt Netto", "-200,00"), ("Umsatzsteuer 19 %", "-38,00"), ("Gesamtbetrag", "-238,00")], []));

        Assert.Empty(result.Lines);
    }

    /// <summary>Der Rabatt mindert die Erstattung und steht im Formular ohne Minus.</summary>
    [Fact]
    public async Task ZeilenrabattBeiNegativerMenge()
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            ["Stornorechnung", .. Numbered],
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75), TableColumn.Text("Menge", 230),
                TableColumn.Money("Einzelpreis", 290, 340), TableColumn.Text("Rabatt", 390),
                TableColumn.Money("Gesamtpreis", 480, 535),
            ],
            [["1", "Beratung", "-2", "100,00", "10 %", "-180,00"]],
            [("Gesamt Netto", "-180,00"), ("Umsatzsteuer 19 %", "-34,20"), ("Gesamtbetrag", "-214,20")], []));

        Assert.Equal(-20.00m, Assert.Single(result.Lines).AllowanceAmount);

        InvoiceDraft draft = Prefilled(result);
        Assert.Equal("20,00", Assert.Single(draft.Lines).AllowanceAmount);
        Assert.Equal(-214.20m, Calculate(draft)?.GrandTotal);
    }

    [Fact]
    public async Task EigeneAuswahlBleibtStehen()
    {
        InvoiceDetectionResult result = await DetectWith(["Gutschrift", .. Numbered], isNegative: true);
        var draft = new InvoiceDraft { Kind = InvoiceKind.Replacement };

        DraftPrefiller.Apply(draft, result);

        Assert.Equal(InvoiceKind.Replacement, draft.Kind);
    }

    private static void AssertOrdinary(InvoiceDetectionResult result)
    {
        Assert.Null(result.Kind);
        Assert.False(result.IsKindUnclear);
        Assert.Null(result.PrecedingInvoiceNumber);
        Assert.Equal(InvoiceKind.Invoice, Prefilled(result).Kind);
    }

    private Task<InvoiceDetectionResult> DetectWith(
        IReadOnlyList<string> intro, bool isNegative, string name = "Beratung", IReadOnlyList<string>? notes = null)
    {
        string sign = isNegative ? "-" : string.Empty;

        return Detect(LayoutTablePdf.CreateInvoice(
            [.. intro, "Vielen Dank für die gute und angenehme Zusammenarbeit im letzten Jahr."],
            Columns(),
            [["1", name, sign + "2", "100,00", sign + "200,00"]],
            [
                ("Gesamt Netto", sign + "200,00 EUR"), ("Umsatzsteuer 19 %", sign + "38,00 EUR"),
                ("Gesamtbetrag", sign + "238,00 EUR"),
            ],
            notes ?? []));
    }

    private static TableColumn[] Columns()
        =>
        [
            TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75),
            TableColumn.Text("Menge", 230), TableColumn.Money("Einzelpreis", 290, 340),
            TableColumn.Money("Gesamtpreis", 480, 535),
        ];
}
