using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>ER-040-DET-01 – die Leitweg-ID aus der PDF, nur wenn sie eindeutig ist.</summary>
public sealed class LeitwegIdDetectionTests : IDisposable
{
    private const string Valid = "04011000-12345-03";

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    [Theory]
    [InlineData("Leitweg-ID: 04011000-12345-03")]
    [InlineData("Leitweg-ID 04011000-12345-03")]
    [InlineData("Leitweg ID: 04011000-12345-03")]
    [InlineData("LeitwegID: 04011000-12345-03")]
    [InlineData("Ihre Leitweg-ID: 04011000-12345-03")]
    [InlineData("Käuferreferenz (Leitweg-ID): 04011000-12345-03")]
    [InlineData("Leitweg-ID: 04011000-12345-03, Kundennummer: 0815")]
    public async Task HinterDerBeschriftungWirdSieÜbernommen(string line)
    {
        InvoiceDetectionResult result = await Detect("Rechnungsnummer: RE-2026-0401", line);
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, result);

        Assert.Equal(Valid, draft.BuyerReference);
        Assert.Equal(FieldOrigin.DetectedReliably, draft.OriginOf(nameof(draft.BuyerReference)));
        Assert.Equal("RE-2026-0401", draft.InvoiceNumber);
        Assert.Contains(
            DetectionOverview.Describe(result),
            entry => entry.Text.Contains(Valid, StringComparison.Ordinal));

        // Welches Format der Empfänger verlangt, entscheidet der Nutzer.
        Assert.Equal(EInvoiceFormat.Zugferd, draft.OutputFormat);
    }

    [Theory]
    [InlineData("Leitweg-ID: 04011000-12345-04")]
    [InlineData("Leitweg-ID: 04011000-12354-03")]
    [InlineData("Leitweg-ID: siehe Auftrag")]
    [InlineData("Leitweg-ID: 04011000-12345-03-1")]
    [InlineData("Leitweg-ID: 04011000-12345-031")]
    [InlineData("Unsere Leitweg-ID: 04011000-12345-03")]
    [InlineData("Kundennummer: 04011000-12345-03")]
    [InlineData("04011000-12345-03")]
    [InlineData("Die Leitweg-ID finden Sie im Auftrag 04011000-12345-03")]
    public async Task OhneSichereAngabeBleibtDasFeldLeer(string line)
        => Assert.Null((await Detect("Rechnungsnummer: RE-2026-0401", line)).BuyerReference);

    [Theory]
    [InlineData("Leitweg-ID: 04011000-1234512345-06")]
    [InlineData("Leitweg-ID: 04011000-12345-04")]
    public async Task EineZweiteAbweichendeAngabeHebtSieAuf(string second)
        => Assert.Null((await Detect($"Leitweg-ID: {Valid}", second)).BuyerReference);

    [Fact]
    public async Task DieselbeAngabeZweimalStörtNicht()
        => Assert.Equal(Valid, (await Detect($"Leitweg-ID: {Valid}", $"Ihre Leitweg-ID: {Valid}")).BuyerReference?.Value);

    /// <summary>Die meisten Rechnungen haben keine. Das ist kein Befund.</summary>
    [Fact]
    public async Task DasFehlenWirdNichtGemeldet()
        => Assert.DoesNotContain(
            DetectionOverview.Describe(await Detect("Rechnungsnummer: RE-2026-0401")),
            entry => entry.Text.Contains("Leitweg", StringComparison.Ordinal));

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
