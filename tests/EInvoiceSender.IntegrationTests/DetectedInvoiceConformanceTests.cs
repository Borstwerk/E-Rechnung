using System.Runtime.Versioning;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Storage;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using EInvoiceSender.Core.Zugferd;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.IntegrationTests;

/// <summary>
/// ER-041 – eine Rechnung mit zweizeiligem Kopf, genauen Einzelpreisen und
/// Kurzform des Zahlungsziels läuft von der PDF bis zur fertigen Datei.
/// </summary>
[Collection(ExternalValidatorTestGroup.Name)]
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public sealed class DetectedInvoiceConformanceTests(ExternalValidatorFixture fixture) : IDisposable
{
    private readonly PdfAnalyzer _analyzer = PipelineParts.Analyzer();
    private readonly string _directory = Directory.CreateTempSubdirectory("borstwerk-erkennung-").FullName;

    private string Source => Path.Combine(_directory, "rechnung.pdf");

    [Fact]
    public async Task DieErkannteRechnungErgibtEineGültigeZugferdDatei()
    {
        string file = await CreateAsync(EInvoiceFormat.Zugferd);

        ValidationReport report = await fixture.RequireValidator()
            .ValidateAsync(file, TestContext.Current.CancellationToken);

        Assert.False(report.HasErrors, Describe(report));
        Assert.Contains(report.Findings, finding => finding.RuleId == "APP-EXT-000");
    }

    [Fact]
    public async Task DieErkannteRechnungErgibtEineGültigeXRechnung()
    {
        byte[] xml = await File.ReadAllBytesAsync(
            await CreateAsync(EInvoiceFormat.XRechnung), TestContext.Current.CancellationToken);

        KositVerdict verdict = Assert.Single(await KositValidator.CheckAsync(
            fixture.RepositoryRoot, new Dictionary<string, byte[]> { ["erkannt"] = xml },
            TestContext.Current.CancellationToken)).Value;

        Assert.True(verdict.WasCheckedAsXRechnung);
        Assert.True(verdict.Accepted, string.Join(", ", verdict.Errors));

        string text = System.Text.Encoding.UTF8.GetString(xml);
        Assert.Contains(">0.1234<", text, StringComparison.Ordinal);
        Assert.Contains(">20270114<", text, StringComparison.Ordinal);
        Assert.Contains(">14Tg/3%/30<", text, StringComparison.Ordinal);
    }

    private async Task<string> CreateAsync(EInvoiceFormat format)
    {
        await File.WriteAllBytesAsync(Source, Pdf(), TestContext.Current.CancellationToken);

        InvoiceDetectionResult detection = await new InvoiceDataDetector(
                new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
                NullLogger<InvoiceDataDetector>.Instance)
            .DetectAsync(Source, null, TestContext.Current.CancellationToken);

        // Ergänzt wird nur, was auf dieser Rechnung nicht steht.
        var draft = new InvoiceDraft
        {
            OutputFormat = format,
            SellerName = "Musterbau Beispiel GmbH",
            SellerStreet = "Musterstraße 10",
            SellerPostalCode = "18055",
            SellerCity = "Rostock",
            SellerVatId = "DE136695976",
            SellerEmail = "rechnung@example.com",
            SellerContactName = "Rechnungsstelle",
            SellerContactPhone = "+49 381 1234567",
            BuyerName = "Beispielstadt",
            BuyerStreet = "Amtsweg 1",
            BuyerPostalCode = "18055",
            BuyerCity = "Rostock",
            BuyerCountry = "DE",
            BuyerEmail = "eingang@example.org",
            BuyerReference = "04011000-12345-03",
            BankIban = "DE89370400440532013000",
            DeliveryDate = new DateOnly(2026, 12, 14),
        };
        DraftPrefiller.Apply(draft, detection);

        ValidationReport built = draft.TryBuildInvoice(out Invoice? invoice);
        Assert.False(built.HasErrors, Describe(built));
        Assert.Equal([0.1234m, 45.678m], invoice!.Lines.Select(line => line.NetUnitPrice));
        Assert.Equal(new DateOnly(2027, 1, 14), invoice.DueDate);

        var service = new EInvoiceService(
            PipelineParts.Preflight(_analyzer),
            new En16931RuleValidator(),
            [new CiiInvoiceWriter(), new CiiInvoiceWriter(EInvoiceFormat.XRechnung)],
            new CiiInvoiceReader(),
            new PdfAInvoiceComposer(_analyzer, NullLogger<PdfAInvoiceComposer>.Instance),
            PipelineParts.RasterComposer(),
            _analyzer,
            new FileStorage(NullLogger<FileStorage>.Instance),
            new TemporaryWorkspaceFactory(),
            new StubClock(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(1))),
            [],
            NullLogger<EInvoiceService>.Instance);

        CreateEInvoiceResult result = await service.CreateAsync(
            new CreateEInvoiceRequest(
                Source, invoice, ContentMatchConfirmed: true, Path.Combine(_directory, "ausgabe"),
                RasterFallbackConfirmed: true, Format: format),
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.Succeeded, Describe(result.Report));

        return result.OutputFile!.FullPath;
    }

    /// <summary>1000 × 0,1234 und 2 × 45,678 ergeben 214,76 netto.</summary>
    private static byte[] Pdf()
    {
        (string Text, double Left, double Top)[] page =
        [
            ("Musterbau Beispiel GmbH", 56, 32), ("Rechnungsnummer: RE-2026-0301", 56, 50),
            ("Rechnungsdatum: 15.12.2026", 56, 68),
            ("Pos.", 30, 120), ("Bezeichnung", 80, 120), ("Menge", 220, 120), ("Einheit", 265, 120),
            ("Einzel-", 350, 120), ("Gesamt-", 465, 120), ("preis", 350, 133), ("preis", 465, 133),
            ("1", 30, 155), ("Kopien", 80, 155), ("1000", 220, 155), ("Stk.", 265, 155),
            ("0,1234", 365, 155), ("123,40", 480, 155),
            ("2", 30, 173), ("Papier", 80, 173), ("2", 220, 173), ("Stk.", 265, 173),
            ("45,678", 365, 173), ("91,36", 485, 173),
            ("Gesamt Netto", 30, 200), ("214,76", 480, 200),
            ("Umsatzsteuer 19 %", 30, 218), ("40,80", 485, 218),
            ("Gesamtbetrag", 30, 236), ("255,56", 480, 236),
            ("14Tg/3%/30", 56, 270),
        ];

        return TextPdfBuilder.CreatePositioned([.. page.Select(p => new PositionedPdfText(p.Text, p.Left, p.Top))]);
    }

    private static string Describe(ValidationReport report)
        => string.Join(" | ", report.Findings.Where(f => f.Severity == FindingSeverity.Error)
            .Select(f => $"{f.RuleId}: {f.Message} [{f.TechnicalDetail}]"));

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
