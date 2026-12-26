using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-060-DET-02 – Rechnungen auf Briefpapier, über den produktiven Weg vom
/// PDF-Text bis zum Erkennungsergebnis. Grundlage ist dieselbe Rechnung wie in
/// <see cref="OfficeInvoiceDetectionTests"/>.
/// </summary>
public sealed class LetterheadDetectionTests : IDisposable
{
    private const string SenderLine = "Elektro Eigen GmbH - Hafenstraße 12 - 18055 Rostock";

    private static readonly OfficeInvoicePdf NumberElsewhere = new()
    {
        Heading = "Rechnung",
        Details = [("Rechnungs-Nr.:", "5012"), ("Datum:", "12.08.2026")],
    };

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    // --------------------------------------------------------- Doppeldruck

    [Theory]
    [InlineData(0)]
    [InlineData(0.3)]
    [InlineData(0.9)]
    public async Task DoppeltGedruckterTextZähltEinmal(double offset)
        => AssertComplete(await Detect(new OfficeInvoicePdf { SecondPrintOffset = offset }));

    /// <summary>
    /// Ein größerer Versatz ist nicht verstanden. Dann bleibt die Nummer leer;
    /// eine halb bereinigte wie „50112“ sähe richtig aus und wäre falsch.
    /// </summary>
    [Theory]
    [InlineData(1.1)]
    [InlineData(1.5)]
    public async Task WeiterVersetzterDoppeldruckErgibtKeineFalschenWerte(double offset)
    {
        InvoiceDetectionResult result = await Detect(new OfficeInvoicePdf { SecondPrintOffset = offset });

        Assert.Empty(result.Lines);
        Assert.Null(result.InvoiceNumber);
        Assert.Null(result.Totals.Gross);
    }

    [Fact]
    public async Task EchteDoppelbuchstabenUndZiffernBleiben()
    {
        PdfTextResult text = await Read(TextPdfBuilder.CreatePositioned(
            [new("Schnelllauf 1100,00 lll ... 111", 60, 100)]));

        Assert.Equal("Schnelllauf 1100,00 lll ... 111", Assert.Single(text.Lines).Text);
    }

    // ----------------------------------------------------- Senkrechter Text

    /// <summary>Der Text beginnt auf der Höhe von Anschrift, Kopf, Position oder Summe.</summary>
    [Theory]
    [InlineData(25, 164)]
    [InlineData(25, 339)]
    [InlineData(25, 364)]
    [InlineData(25, 394)]
    [InlineData(580, 339)]
    [InlineData(580, 364)]
    public async Task SenkrechterTextAmRandStörtNicht(double left, double top)
        => AssertComplete(await Detect(new OfficeInvoicePdf
        {
            Additional = [new("Elektro Eigen GmbH - Amtsgericht Rostock", left, top, Upright: true)],
        }));

    [Fact]
    public async Task WaagerechterTextInDerTabelleVerwirftSieWeiterhin()
        => Assert.Empty((await Detect(new OfficeInvoicePdf
        {
            Additional = [new("Elektro Eigen GmbH", 25, 339)],
        })).Lines);

    // ------------------------------------------- Absender über der Anschrift

    [Fact]
    public async Task AbsenderInZweiZeilenIstNichtDerKäufer()
        => AssertComplete(await Detect(new OfficeInvoicePdf
        {
            Additional =
            [
                new("Elektro Eigen GmbH", 60, 134),
                new("Hafenstraße 12 - 18055 Rostock", 60, 142),
            ],
        }));

    [Fact]
    public async Task NameOhneAbsenderortBleibtMehrdeutig()
        => Assert.Null((await Detect(new OfficeInvoicePdf
        {
            Additional = [new("Elektro Eigen GmbH", 60, 142)],
        })).Buyer.Name);

    // --------------------------------------------- Überschrift ohne Nummer

    [Fact]
    public async Task ÜberschriftOhneNummerGenügtMitAbsenderzeile()
        => AssertComplete(await Detect(WithNumberElsewhere(new PositionedPdfText(SenderLine, 60, 142))));

    /// <summary>
    /// Ohne Absenderzeile könnte die Anschrift der eigene Briefkopf sein.
    /// Eine Länderkennung vor der Postleitzahl ist keine Absenderzeile.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("18055 Rostock")]
    [InlineData("D-18055 Rostock")]
    public async Task ÜberschriftOhneNummerGenügtAlleinNicht(string? above)
        => Assert.Null((await Detect(above is null
            ? NumberElsewhere
            : WithNumberElsewhere(new PositionedPdfText(above, 60, 142)))).Buyer.Name);

    [Fact]
    public async Task ZweiteÜberschriftOhneNummerStörtNicht()
        => AssertComplete(await Detect(new OfficeInvoicePdf { Additional = [new("Rechnung", 60, 280)] }));

    public void Dispose()
    {
        foreach (string file in _temporaryFiles)
        {
            File.Delete(file);
        }
    }

    private static OfficeInvoicePdf WithNumberElsewhere(PositionedPdfText additional) => new()
    {
        Heading = NumberElsewhere.Heading,
        Details = NumberElsewhere.Details,
        Additional = [additional],
    };

    private static void AssertComplete(InvoiceDetectionResult result)
    {
        Assert.Equal(
            ["Netzwerkkabel Kategorie 7", "Tastatur mit Zubehör"],
            result.Lines.Select(line => line.Name));
        Assert.Equal([2m, 1m], result.Lines.Select(line => line.Quantity));
        Assert.Equal([120.00m, 60.00m], result.Lines.Select(line => line.NetUnitPrice));
        Assert.Equal("Muster Technik GmbH", result.Buyer.Name?.Value);
        Assert.Equal("Beispielweg 7", result.Buyer.Street?.Value);
        Assert.Equal("Rostock", result.Buyer.City?.Value);
        Assert.Equal("5012", result.InvoiceNumber?.Value);
        Assert.Equal(new DateOnly(2026, 8, 12), result.IssueDate?.Value);
        Assert.Equal(357.00m, result.Totals.Gross?.Value);
    }

    private async Task<InvoiceDetectionResult> Detect(OfficeInvoicePdf invoice)
        => await _detector.DetectAsync(
            await Save(invoice.Create()), cancellationToken: TestContext.Current.CancellationToken);

    private async Task<PdfTextResult> Read(byte[] pdf)
        => await new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance)
            .ExtractAsync(await Save(pdf), TestContext.Current.CancellationToken);

    private async Task<string> Save(byte[] pdf)
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        _temporaryFiles.Add(path);
        await File.WriteAllBytesAsync(path, pdf, TestContext.Current.CancellationToken);

        return path;
    }
}
