using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-033-DET-03 – Angaben, die ausdrücklich in der Rechnung stehen, aber
/// anders beschriftet sind als bisher bekannt.
/// </summary>
public sealed class InvoiceHeaderFieldTests : IDisposable
{
    private static readonly DateOnly IssueDate = new(2026, 12, 15);

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    // ------------------------------------------------------ Rechnungsnummer

    [Theory]
    [InlineData("Beleg-Nr.: RE-2026-0301")]
    [InlineData("Belegnr.: RE-2026-0301")]
    [InlineData("Beleg Nr. RE-2026-0301")]
    [InlineData("Belegnummer: RE-2026-0301")]
    public async Task BelegnummerLiefertDieRechnungsnummer(string line)
        => Assert.Equal("RE-2026-0301", (await Detect(line)).InvoiceNumber?.Value);

    /// <summary>Eine ausdrückliche Rechnungsnummer hat Vorrang vor „Beleg-Nr.“.</summary>
    [Fact]
    public async Task RechnungsnummerHatVorrangVorDerBelegnummer()
        => Assert.Equal("RE-2026-0301", (await Detect(
            "Rechnungsnummer: RE-2026-0301", "Beleg-Nr.: 998877")).InvoiceNumber?.Value);

    [Theory]
    [InlineData("Lieferschein, Beleg-Nr.: 998877")]
    [InlineData("Storno zu Beleg-Nr.: 998877")]
    [InlineData("Zahlungsbeleg-Nr.: 998877")]
    [InlineData("Beleg-Nr.: siehe Anlage")]
    [InlineData("Beleg-Nr.: 15.12.2026")]
    public async Task AndereBelegangabenZählenNicht(string line)
        => Assert.Null((await Detect(line)).InvoiceNumber);

    // --------------------------------------------------------- Bestellnummer

    /// <summary>ER-034-UI-01: Die Bestellnummer des Kunden aus eindeutigen Beschriftungen.</summary>
    [Theory]
    [InlineData("Ihre Bestellnummer: PO-4711", "PO-4711")]
    [InlineData("Bestellnummer: 4500012345", "4500012345")]
    [InlineData("Bestell-Nr.: 2026/118", "2026/118")]
    [InlineData("Bestellnr. 2026-118", "2026-118")]
    [InlineData("Ihre Bestellung Nr. B-77 vom 01.12.2026", "B-77")]
    [InlineData("Ihre Bestellung: B-77", "B-77")]
    [InlineData("Kundenbestellnummer: B-77", "B-77")]
    public async Task BestellnummerWirdÜbernommen(string line, string expected)
    {
        InvoiceDetectionResult result = await Detect("Rechnungsnummer: RE-2026-0301", line);
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, result);

        Assert.Equal(expected, draft.OrderReference);
        Assert.Equal("RE-2026-0301", draft.InvoiceNumber);
        Assert.Contains(DetectionOverview.Describe(result), entry => entry.Text.Contains(expected, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Unsere Bestellnummer: 4711")]
    [InlineData("Ihre Bestellung vom 01.12.2026")]
    [InlineData("Ihre Bestellung: 01.12.2026")]
    [InlineData("Bestellnummer: siehe Anlage")]
    [InlineData("Bestellnummer: 4711, Kundennummer: 0815")]
    [InlineData("Bitte geben Sie bei Bestellung 4711 an.")]
    public async Task UnklareBestellangabeBleibtLeer(string line)
        => Assert.Null((await Detect(line)).OrderReference);

    [Fact]
    public async Task ZweiBestellnummernBleibenLeer()
        => Assert.Null((await Detect("Bestellnummer: 4711", "Ihre Bestellnummer: 4712")).OrderReference);

    /// <summary>Die Angabe ist freiwillig. Ihr Fehlen ist kein Befund.</summary>
    [Fact]
    public async Task FehlendeBestellnummerWirdNichtGemeldet()
        => Assert.DoesNotContain(
            DetectionOverview.Describe(await Detect("Rechnungsnummer: RE-2026-0301")),
            entry => entry.Text.Contains("Bestell", StringComparison.Ordinal));

    // -------------------------------------------------------- Leistungsdatum

    [Theory]
    [InlineData("Das Rechnungsdatum entspricht dem Leistungsdatum.")]
    [InlineData("(Das Rechnungsdatum entspricht dem Leistungsdatum!)")]
    [InlineData("Das Datum der Rechnung entspricht dem Leistungsdatum")]
    [InlineData("Leistungsdatum entspricht Rechnungsdatum")]
    [InlineData("Das Liefer-/Leistungsdatum entspricht dem Rechnungsdatum.")]
    [InlineData("Rechnungsdatum = Lieferdatum")]
    [InlineData("Rechnungsdatum ist gleich Leistungsdatum")]
    public async Task GleichgesetztesDatumWirdZurPrüfungÜbernommen(string sentence)
    {
        InvoiceDetectionResult result = await Detect("Rechnungsdatum: 15.12.2026", sentence);

        Assert.Equal(IssueDate, result.DeliveryDate?.Value);
        Assert.Equal(DetectionConfidence.Medium, result.DeliveryDate?.Confidence);
        Assert.Equal(DetectionConfidence.High, result.IssueDate?.Confidence);
    }

    [Theory]
    [InlineData("Sofern nicht anders angegeben, entspricht das Liefer-/Leistungsdatum dem Rechnungsdatum.")]
    [InlineData("Falls nicht anders vermerkt: Leistungsdatum = Rechnungsdatum")]
    [InlineData("Das Rechnungsdatum entspricht nicht dem Leistungsdatum.")]
    [InlineData("Wenn das Rechnungsdatum dem Leistungsdatum entspricht")]
    public async Task EingeschränkteAussageGiltNichtAlsAngabe(string sentence)
        => Assert.Null((await Detect("Rechnungsdatum: 15.12.2026", sentence)).DeliveryDate);

    /// <summary>Die Einschränkung kann in der Zeile davor stehen.</summary>
    [Fact]
    public async Task EinschränkungInDerZeileDavorGiltEbenfalls()
        => Assert.Null((await Detect(
            "Rechnungsdatum: 15.12.2026",
            "Soweit nicht anders angegeben gilt:",
            "Das Leistungsdatum entspricht dem Rechnungsdatum.")).DeliveryDate);

    [Fact]
    public async Task OhneRechnungsdatumBleibtDasLeistungsdatumLeer()
        => Assert.Null((await Detect("Das Rechnungsdatum entspricht dem Leistungsdatum.")).DeliveryDate);

    [Fact]
    public async Task EigeneAngabenHabenVorrangVorDerGleichsetzung()
    {
        InvoiceDetectionResult date = await Detect(
            "Rechnungsdatum: 15.12.2026", "Leistungsdatum: 14.12.2026",
            "Das Rechnungsdatum entspricht dem Leistungsdatum.");
        InvoiceDetectionResult period = await Detect(
            "Rechnungsdatum: 15.12.2026", "Leistungszeitraum: 01.12.2026 - 14.12.2026",
            "Das Rechnungsdatum entspricht dem Leistungsdatum.");

        Assert.Equal(new DateOnly(2026, 12, 14), date.DeliveryDate?.Value);
        Assert.Null(period.DeliveryDate);
    }

    /// <summary>
    /// Der Satz nennt selbst kein Datum. Das nächste in der Zeile darunter
    /// gehört nicht zu ihm.
    /// </summary>
    [Fact]
    public async Task DatumUnterDemSatzGehörtNichtDazu()
    {
        InvoiceDetectionResult result = await Detect(
            "Rechnung Nr. RE-2026-0301", "Datum: 15.12.2026",
            "Das Rechnungsdatum entspricht dem Leistungsdatum.",
            "Bitte zahlen Sie bis 29.12.2026.");

        Assert.Equal(IssueDate, result.IssueDate?.Value);
        Assert.Equal(IssueDate, result.DeliveryDate?.Value);
    }

    // ------------------------------------------------------- Leistungsmonat

    [Theory]
    [InlineData("Leistungsmonat: Dezember 2026", 12, 31)]
    [InlineData("Leistungsmonat Februar 2026", 2, 28)]
    [InlineData("Leistungsmonat: 12/2026", 12, 31)]
    [InlineData("Leistungsmonat: März 2026", 3, 31)]
    [InlineData("Leistungsmonat: 2/2028", 2, 29, 2028)]
    public async Task LeistungsmonatErgibtDenGanzenMonat(
        string line, int month, int lastDay, int year = 2026)
    {
        InvoiceDetectionResult result = await Detect(line);

        Assert.Equal(new DateOnly(year, month, 1), result.BillingPeriodStart?.Value);
        Assert.Equal(new DateOnly(year, month, lastDay), result.BillingPeriodEnd?.Value);
    }

    [Theory]
    [InlineData("Leistungsmonat: Dezember")]
    [InlineData("Leistungsmonat: 13/2026")]
    [InlineData("Leistungszeitraum: Dezember 2026 bis Januar 2027")]
    [InlineData("Der Leistungsmonat ist Dezember 2026, abweichend November")]
    [InlineData("Dezember 2026")]
    public async Task UnvollständigerMonatErgibtKeinenZeitraum(string line)
        => Assert.Null((await Detect(line)).BillingPeriodStart);

    [Fact]
    public async Task GenauerZeitraumHatVorrangVorDemMonat()
        => Assert.Equal(new DateOnly(2026, 12, 14), (await Detect(
            "Leistungszeitraum: 01.12.2026 - 14.12.2026", "Leistungsmonat: Dezember 2026"))
            .BillingPeriodEnd?.Value);

    // ------------------------------------------- Bereits erkannte Köpfe

    /// <summary>
    /// Kopfzeilen aus der Messung vom 24.12.2026, die schon vorher erkannt
    /// wurden und es bleiben müssen.
    /// </summary>
    [Theory]
    [InlineData("Rechnungs-Nr.: RE-2026-0301", "Datum: 15.12.2026", "Lieferdatum: 14.12.2026")]
    [InlineData("Beleg-Nr.: RE-2026-0301", "Belegdatum: 15.12.2026", "Liefer-/Leistungsdatum: 14.12.2026")]
    public async Task KopfMitLeistungsdatum(params string[] lines)
    {
        InvoiceDetectionResult result = await Detect(lines);

        Assert.Equal("RE-2026-0301", result.InvoiceNumber?.Value);
        Assert.Equal(IssueDate, result.IssueDate?.Value);
        Assert.Equal(new DateOnly(2026, 12, 14), result.DeliveryDate?.Value);
    }

    [Fact]
    public async Task TitelMitNummerUndZeitraum()
    {
        InvoiceDetectionResult result = await Detect(
            "Rechnung RE-2026-0301", "Datum: 15.12.2026", "Leistungszeitraum: 01.12.2026 - 14.12.2026",
            "Bitte überweisen Sie den Betrag innerhalb von 14 Tagen.");

        Assert.Equal("RE-2026-0301", result.InvoiceNumber?.Value);
        Assert.Equal(IssueDate, result.IssueDate?.Value);
        Assert.Equal(new DateOnly(2026, 12, 1), result.BillingPeriodStart?.Value);
        Assert.Null(result.DueDate);
    }

    // --------------------------------------------------------- Hilfsmittel

    private async Task<InvoiceDetectionResult> Detect(params string[] lines)
    {
        string path = TestPdfFactory.WriteToTempFile(TextPdfBuilder.Create(
            [
                "Musterbau Beispiel GmbH, Beispielweg 1, 10115 Berlin",
                .. lines,
                "Vielen Dank für Ihren Auftrag und die gute Zusammenarbeit im vergangenen Jahr.",
            ]));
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
