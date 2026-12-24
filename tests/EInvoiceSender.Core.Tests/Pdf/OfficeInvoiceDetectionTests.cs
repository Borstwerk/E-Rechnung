using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-031-DET-01 – Rechnungen im Aufbau älterer Lexware-Vorlagen, über den
/// produktiven Weg vom PDF-Text bis zum Erkennungsergebnis.
///
/// Zu jeder neu zugelassenen Form steht hier die Gegenprobe: Was nur ähnlich
/// aussieht, bleibt weiterhin liegen.
/// </summary>
public sealed class OfficeInvoiceDetectionTests : IDisposable
{
    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    // ---------------------------------------------------------- Positionen

    [Fact]
    public async Task MengeVorBeschreibungMitWährungszeileWirdVollständigErkannt()
    {
        InvoiceDetectionResult result = await Detect(new OfficeInvoicePdf());

        Assert.Equal(
            ["Netzwerkkabel Kategorie 7", "Tastatur mit Zubehör"],
            result.Lines.Select(line => line.Name));
        Assert.Equal([2m, 1m], result.Lines.Select(line => line.Quantity));
        Assert.Equal(["C62", "C62"], result.Lines.Select(line => line.UnitCode));
        Assert.Equal([120.00m, 60.00m], result.Lines.Select(line => line.NetUnitPrice));
        Assert.Equal([19m, 19m], result.Lines.Select(line => line.VatRate));
        Assert.All(result.Lines, line => Assert.Null(line.Description));
    }

    [Fact]
    public async Task WährungszeileIstKeinePflicht()
        => Assert.Equal(2, (await Detect(new OfficeInvoicePdf { SecondHeaderRow = [] })).Lines.Count);

    /// <summary>
    /// Nur der Euro unter Betragsspalten ist verstanden. Eine andere Währung,
    /// ein anderes Wort oder ein Euro unter der Menge sagt etwas aus, das die
    /// Erkennung nicht auswertet.
    /// </summary>
    [Theory]
    [InlineData("USD", 437)]
    [InlineData("brutto", 437)]
    [InlineData("EUR", 114)]
    [InlineData("EUR", 184)]
    public async Task AndereZweiteKopfzeileVerwirftDieTabelle(string text, double left)
        => Assert.Empty((await Detect(new OfficeInvoicePdf
        {
            SecondHeaderRow = [new(text, left, 350), new("EUR", 505, 350)],
        })).Lines);

    [Fact]
    public async Task WährungszeileZwischenPositionenVerwirftDieTabelle()
        => Assert.Empty((await Detect(new OfficeInvoicePdf
        {
            SecondHeaderRow = [],
            Additional = [new("EUR", 437, 371), new("EUR", 505, 371)],
        })).Lines);

    [Fact]
    public async Task WiederholteWährungszeileVerwirftDieTabelle()
        => Assert.Empty((await Detect(new OfficeInvoicePdf
        {
            SecondHeaderRow =
            [
                new("EUR", 437, 348), new("EUR", 505, 348),
                new("EUR", 437, 356), new("EUR", 505, 356),
            ],
        })).Lines);

    [Theory]
    [InlineData("Artikeltext")]
    [InlineData("Bemerkung")]
    public async Task UnbekannteBeschreibungsspalteBleibtUnverstanden(string header)
        => Assert.Empty((await Detect(new OfficeInvoicePdf { DescriptionHeader = header })).Lines);

    [Fact]
    public async Task ZeilenprobeGiltAuchBeiVorangestellterMenge()
        => Assert.Empty((await Detect(new OfficeInvoicePdf { FirstLineTotal = "250,00" })).Lines);

    [Fact]
    public async Task UnbekannteEinheitVerwirftAuchBeiVorangestellterMenge()
        => Assert.Empty((await Detect(new OfficeInvoicePdf { FirstUnit = "Fass" })).Lines);

    /// <summary>Die umgekehrte Reihenfolge gilt nur für einen eindeutigen Aufbau.</summary>
    [Theory]
    [InlineData("Menge", "Einheit", "Text", 1)]
    [InlineData("Menge", "Text", "Einheit", 0)]
    [InlineData("Menge", "Pos", "Text", 0)]
    public async Task ReihenfolgeDerVorderenSpaltenBleibtEng(
        string first, string second, string third, int expected)
    {
        var cells = new Dictionary<string, string>
        {
            ["Menge"] = "2",
            ["Einheit"] = "Stück",
            ["Text"] = "Beratung",
            ["Pos"] = "1",
        };
        byte[] pdf = LayoutTablePdf.Create(
            [
                TableColumn.Text(first, 60),
                TableColumn.Text(second, 150),
                TableColumn.Text(third, 240),
                TableColumn.Money("Einzelpreis", 380, 430),
                TableColumn.Money("Gesamtpreis", 480, 540),
            ],
            [[cells[first], cells[second], cells[third], "100,00", "200,00"]],
            net: "200,00", tax: "38,00", gross: "238,00");

        Assert.Equal(expected, (await Detect(pdf)).Lines.Count);
    }

    // -------------------------------------------------------------- Käufer

    [Fact]
    public async Task AnredeUndAnsprechpersonVerdeckenDenFirmennamenNicht()
    {
        DetectedParty buyer = (await Detect(new OfficeInvoicePdf())).Buyer;

        Assert.Equal("Muster Technik GmbH", buyer.Name?.Value);
        Assert.Equal("Beispielweg 7", buyer.Street?.Value);
        Assert.Equal("18055", buyer.PostalCode?.Value);
        Assert.Equal("Rostock", buyer.City?.Value);
    }

    /// <summary>
    /// Eine Person ist nur dann Ansprechperson, wenn vor ihr genau eine Firma
    /// steht. Steht sie allein, ist sie selbst die Empfängerin.
    /// </summary>
    [Theory]
    [InlineData("Frau Erika Beispiel", "Frau Erika Beispiel")]
    [InlineData("Herrn|Max Beispiel", "Max Beispiel")]
    [InlineData("Muster Technik GmbH|Herr Beispiel", "Muster Technik GmbH")]
    [InlineData("Muster Technik GmbH|Herrn Beispiel|Frau Muster", "Muster Technik GmbH")]
    public async Task EmpfängernameWirdAusAnredeUndPersonAbgeleitet(string lines, string expected)
        => Assert.Equal(expected, (await Detect(Addressed(lines))).Buyer.Name?.Value);

    [Theory]
    [InlineData("Firma")]
    [InlineData("Frau Erika Beispiel|Hinterhaus")]
    [InlineData("Frau Erika Beispiel|Herr Max Beispiel")]
    [InlineData("Muster Technik GmbH|Beispiel Handel AG|Frau Beispiel")]
    [InlineData("Firma|Muster Technik GmbH|Beispiel Handel AG")]
    public async Task MehrdeutigesAnschriftfeldBleibtLeer(string lines)
        => Assert.False((await Detect(Addressed(lines))).Buyer.HasAnything);

    [Fact]
    public async Task AnredeWirdAuchUnterAusdrücklichemAnkerNichtZumNamen()
    {
        byte[] pdf = TextPdfBuilder.Create(
            "Rechnungsnummer: RE-2026-0815",
            "Rechnung an:",
            "Firma",
            "Muster Technik GmbH",
            "Beispielweg 7",
            "18055 Rostock",
            "Ausführliche Leistungsbeschreibung für einen ausreichend langen maschinenlesbaren Text.",
            "Nettobetrag 100,00 EUR",
            "Umsatzsteuer 19 % 19,00 EUR",
            "Gesamtbetrag 119,00 EUR");

        Assert.Equal("Muster Technik GmbH", (await Detect(pdf)).Buyer.Name?.Value);
    }

    // ------------------------------------------------------- Rechnungsdatum

    [Fact]
    public async Task AlleinstehendesDatumWirdMitMittlererSicherheitGelesen()
    {
        InvoiceDetectionResult result = await Detect(new OfficeInvoicePdf());

        Assert.Equal(new DateOnly(2026, 8, 12), result.IssueDate?.Value);
        Assert.Equal(DetectionConfidence.Medium, result.IssueDate?.Confidence);
        Assert.Equal(new DateOnly(2026, 8, 11), result.DeliveryDate?.Value);
    }

    [Theory]
    [InlineData("Druckdatum:")]
    [InlineData("Datum Lieferung:")]
    [InlineData("Datum der Bestellung:")]
    public async Task GenauerBezeichnetesDatumIstKeinRechnungsdatum(string label)
        => Assert.Null((await Detect(new OfficeInvoicePdf
        {
            Details = [("Seite:", "1"), (label, "12.08.2026")],
        })).IssueDate);

    /// <summary>
    /// Unter einer Bestell-, Auftrags- oder Lieferscheinnummer gehört ein
    /// nacktes „Datum“ eher zu dieser Angabe als zur Rechnung.
    /// </summary>
    [Theory]
    [InlineData("Bestellung:")]
    [InlineData("Auftrag Nr.:")]
    [InlineData("Lieferschein:")]
    public async Task DatumUnterFremdemBelegBleibtLeer(string label)
        => Assert.Null((await Detect(new OfficeInvoicePdf
        {
            Details = [("Seite:", "1"), (label, "4711"), ("Datum:", "12.08.2026")],
        })).IssueDate);

    [Fact]
    public async Task WidersprüchlicheDatumsangabenBleibenLeer()
    {
        InvoiceDetectionResult twoLabels = await Detect(new OfficeInvoicePdf
        {
            Additional = [new("Datum: 14.08.2026", 57, 500)],
        });
        InvoiceDetectionResult labelAndPlace = await Detect(new OfficeInvoicePdf
        {
            Additional = [new("Rostock, 14.08.2026", 57, 500)],
        });

        Assert.Null(twoLabels.IssueDate);
        Assert.Null(labelAndPlace.IssueDate);
    }

    [Fact]
    public async Task WiederholtesGleichesDatumBleibtEindeutig()
        => Assert.Equal(new DateOnly(2026, 8, 12), (await Detect(new OfficeInvoicePdf
        {
            Additional = [new("Datum: 12.08.2026", 57, 500)],
        })).IssueDate?.Value);

    [Fact]
    public async Task AusdrücklichesRechnungsdatumSchlägtDasAlleinstehende()
    {
        InvoiceDetectionResult result = await Detect(new OfficeInvoicePdf
        {
            Additional = [new("Rechnungsdatum: 14.08.2026", 57, 500)],
        });

        Assert.Equal(new DateOnly(2026, 8, 14), result.IssueDate?.Value);
        Assert.Equal(DetectionConfidence.High, result.IssueDate?.Confidence);
    }

    // ------------------------------------------------------------- Hilfsmittel

    private static OfficeInvoicePdf Addressed(string lines)
        => new() { Recipient = lines.Split('|') };

    private Task<InvoiceDetectionResult> Detect(OfficeInvoicePdf invoice)
        => Detect(invoice.Create());

    private async Task<InvoiceDetectionResult> Detect(byte[] pdf)
    {
        string path = TestPdfFactory.WriteToTempFile(pdf);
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
