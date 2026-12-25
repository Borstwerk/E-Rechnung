using System.Runtime.Versioning;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Storage;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using EInvoiceSender.Core.Zugferd;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.IntegrationTests;

/// <summary>
/// Der vollständige Ablauf mit dem Ausgabeformat XRechnung
/// (ER-040-OUT-01 und ER-040-XML-01): eine XML-Datei, keine PDF.
/// </summary>
[Collection(ExternalValidatorTestGroup.Name)]
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public sealed class XRechnungPipelineTests(ExternalValidatorFixture fixture) : IDisposable
{
    private readonly PdfAnalyzer _analyzer = PipelineParts.Analyzer();
    private readonly CiiInvoiceReader _reader = new();
    private readonly string _directory = Directory.CreateTempSubdirectory("borstwerk-xrechnung-").FullName;

    private string Output => Path.Combine(_directory, "ausgabe");

    /// <summary>Die vier Durchstiche des Nachweises, von der PDF bis zur gespeicherten Datei.</summary>
    [Fact]
    public async Task DieGespeichertenDateienBestehenDenKositValidator()
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        foreach ((string key, Invoice invoice) in new[]
                 {
                     ("regelsteuersatz", Scenario("01-dienstleistung-19")),
                     ("zwei-steuersaetze", Scenario("03-mehrere-saetze")),
                     ("rabatt-und-versand", Scenario("05-rabatt")),
                     ("kleinunternehmer", SmallBusiness()),
                 })
        {
            CreateEInvoiceResult result = await CreateAsync(TestPdfFactory.CreateSimplePdf(), invoice);

            Assert.True(result.Succeeded, Describe(result));
            files[key] = await File.ReadAllBytesAsync(
                result.OutputFile!.FullPath, TestContext.Current.CancellationToken);
        }

        IReadOnlyDictionary<string, KositVerdict> verdicts = await KositValidator.CheckAsync(
            fixture.RepositoryRoot, files, TestContext.Current.CancellationToken);

        Assert.All(verdicts, entry =>
        {
            Assert.True(entry.Value.WasCheckedAsXRechnung, entry.Key);
            Assert.True(entry.Value.Accepted, $"{entry.Key}: {string.Join(", ", entry.Value.Errors)}");
        });
    }

    [Fact]
    public async Task EsEntstehtGenauEineXmlDateiMitBericht()
    {
        byte[] pdf = TestPdfFactory.CreateSimplePdf();
        CreateEInvoiceResult result = await CreateAsync(pdf, Scenario("01-dienstleistung-19"));

        Assert.True(result.Succeeded, Describe(result));
        Assert.Equal(EInvoiceFormat.XRechnung, result.Format);
        Assert.Equal(CiiConstants.ProfileXRechnung, result.ProfileId);
        Assert.Equal("RE-2026-0001_Beispielkunde_AG_XRechnung.xml", Path.GetFileName(result.OutputFile!.FullPath));
        Assert.Equal(
            [".json", ".txt", ".xml"],
            Directory.GetFiles(Output).Select(path => Path.GetExtension(path)).Order(StringComparer.Ordinal));

        byte[] written = await File.ReadAllBytesAsync(
            result.OutputFile.FullPath, TestContext.Current.CancellationToken);
        Assert.Equal(CiiConstants.ProfileXRechnung, _reader.ReadProfileId(written));
        Assert.Equal(FileStorage.ComputeSha256(written), result.OutputFile.Sha256);
        Assert.Equal(pdf, await File.ReadAllBytesAsync(Source, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Der Bericht nennt nur, was wirklich lief. Eine XML hat keine PDF/A-Stufe,
    /// und der ausgelassene Schritt heißt übersprungen, nicht bestanden.
    /// </summary>
    [Fact]
    public async Task DerBerichtSagtNichtsÜberPdfA()
    {
        CreateEInvoiceResult result = await CreateAsync(
            TestPdfFactory.CreatePdfWithNonEmbeddedFont(), Scenario("01-dienstleistung-19"));

        Assert.True(result.Succeeded, Describe(result));

        string report = await File.ReadAllTextAsync(
                            result.ReportTextFile!.FullPath, TestContext.Current.CancellationToken)
                        + await File.ReadAllTextAsync(
                            result.ReportJsonFile!.FullPath, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("PDF/A", report, StringComparison.Ordinal);
        Assert.DoesNotContain("Originalseiten", report, StringComparison.Ordinal);
        Assert.Contains("Reine XML-Datei", report, StringComparison.Ordinal);
        Assert.Contains("XRechnung 3.0", report, StringComparison.Ordinal);

        Assert.Equal(9, result.CompletedSteps.Count);
        Assert.Equal(
            StepState.Skipped, result.CompletedSteps.Single(s => s.Step == PipelineStep.ComposePdfA).State);
        Assert.Equal(
            StepState.Succeeded, result.CompletedSteps.Single(s => s.Step == PipelineStep.ReopenAndExtract).State);
    }

    public static TheoryData<string, byte[]> OnlyEmbeddingObstacles => new()
    {
        { "Schriften nicht eingebettet", TestPdfFactory.CreatePdfWithNonEmbeddedFont() },
        { "Schriften fehlen, fremder Anhang", TestPdfFactory.CreatePdfWithNonEmbeddedFontAndAttachment() },
        { "digital signiert", TestPdfFactory.CreateSignedPdf() },
        { "Rechte eingeschränkt", TestPdfFactory.CreatePdfWithOwnerPassword() },
    };

    [Theory]
    [MemberData(nameof(OnlyEmbeddingObstacles), DisableDiscoveryEnumeration = true)]
    public async Task WasNurDasEinbettenBetrifftHältDieXRechnungNichtAuf(string description, byte[] pdf)
    {
        CreateEInvoiceResult xrechnung = await CreateAsync(pdf, Scenario("01-dienstleistung-19"));
        CreateEInvoiceResult zugferd = await CreateAsync(
            pdf, Scenario("01-dienstleistung-19"), EInvoiceFormat.Zugferd);

        Assert.True(xrechnung.Succeeded, $"{description}: {Describe(xrechnung)}");
        Assert.False(zugferd.Succeeded, description);
    }

    public static TheoryData<string, byte[]> RealObstacles => new()
    {
        { "beschädigt", TestPdfFactory.CreateDamagedPdf() },
        { "keine PDF", TestPdfFactory.CreateNonPdf() },
        { "Kennwort zum Öffnen", TestPdfFactory.CreatePdfWithUserPassword() },
        { "aktive Inhalte", TestPdfFactory.CreatePdfWithNonEmbeddedFontAndJavaScript() },
    };

    [Theory]
    [MemberData(nameof(RealObstacles), DisableDiscoveryEnumeration = true)]
    public async Task EineUnbrauchbarePdfHältAuchDieXRechnungAuf(string description, byte[] pdf)
    {
        CreateEInvoiceResult result = await CreateAsync(pdf, Scenario("01-dienstleistung-19"));

        Assert.False(result.Succeeded, description);
        Assert.Contains(result.Report.Findings, f => f.Severity == FindingSeverity.Error);
        AssertNothingSaved();
    }

    [Fact]
    public async Task EineFehlendePflichtangabeVerhindertNurDieXRechnung()
    {
        Invoice invoice = Scenario("01-dienstleistung-19") with { BuyerReference = null };

        CreateEInvoiceResult result = await CreateAsync(TestPdfFactory.CreateSimplePdf(), invoice);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Report.Findings, f => f.RuleId == "APP-XRE-011");
        AssertNothingSaved();

        Assert.True((await CreateAsync(
            TestPdfFactory.CreateSimplePdf(), invoice, EInvoiceFormat.Zugferd)).Succeeded);
    }

    /// <summary>Die Gegenprüfung greift auch ohne PDF.</summary>
    [Fact]
    public async Task EineVerfälschteXmlWirdNichtGespeichert()
    {
        CreateEInvoiceResult result = await CreateAsync(
            TestPdfFactory.CreateSimplePdf(),
            Scenario("01-dienstleistung-19"),
            writer: new TamperingWriter(
                new CiiInvoiceWriter(EInvoiceFormat.XRechnung),
                i => i with { Seller = i.Seller with { SellerIdentifier = "FALSCH" } }));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Report.Findings, f => f.RuleId == "APP-USE-014");
        AssertNothingSaved();
    }

    /// <summary>
    /// Verglichen wird mit der Datei, die wirklich auf der Platte steht, nicht
    /// mit den Bytes im Speicher.
    /// </summary>
    [Fact]
    public async Task EineBeimSchreibenVeränderteDateiWirdNichtAusgeliefert()
    {
        CreateEInvoiceResult result = await CreateAsync(
            TestPdfFactory.CreateSimplePdf(),
            Scenario("01-dienstleistung-19"),
            workspaces: new DamagingWorkspaceFactory());

        Assert.False(result.Succeeded);
        Assert.Contains(result.Report.Findings, f => f.RuleId == "APP-USE-023");
        AssertNothingSaved();
    }

    /// <summary>
    /// Eine schon enthaltene Rechnung bleibt in der PDF, wie sie ist. Ersetzt
    /// wird nichts, also ist auch nichts zu bestätigen.
    /// </summary>
    [Fact]
    public async Task EineHybridePdfBrauchtKeineErsetzungsbestätigung()
    {
        CreateEInvoiceResult hybrid = await CreateAsync(
            TestPdfFactory.CreateSimplePdf(), Scenario("01-dienstleistung-19"), EInvoiceFormat.Zugferd);
        byte[] pdf = await File.ReadAllBytesAsync(
            hybrid.OutputFile!.FullPath, TestContext.Current.CancellationToken);

        CreateEInvoiceResult result = await CreateAsync(pdf, Scenario("01-dienstleistung-19"));

        Assert.True(result.Succeeded, Describe(result));
    }

    // ------------------------------------------------------------ Hilfsmittel

    private string Source => Path.Combine(_directory, "rechnung.pdf");

    private async Task<CreateEInvoiceResult> CreateAsync(
        byte[] pdf,
        Invoice invoice,
        EInvoiceFormat format = EInvoiceFormat.XRechnung,
        IInvoiceXmlWriter? writer = null,
        ITemporaryWorkspaceFactory? workspaces = null)
    {
        await File.WriteAllBytesAsync(Source, pdf, TestContext.Current.CancellationToken);

        var service = new EInvoiceService(
            PipelineParts.Preflight(_analyzer),
            new En16931RuleValidator(),
            [new CiiInvoiceWriter(), writer ?? new CiiInvoiceWriter(EInvoiceFormat.XRechnung)],
            _reader,
            new PdfAInvoiceComposer(_analyzer, NullLogger<PdfAInvoiceComposer>.Instance),
            PipelineParts.RasterComposer(),
            _analyzer,
            new FileStorage(NullLogger<FileStorage>.Instance),
            workspaces ?? new TemporaryWorkspaceFactory(),
            new StubClock(new DateTimeOffset(2026, 4, 1, 10, 0, 0, TimeSpan.FromHours(2))),
            [],
            NullLogger<EInvoiceService>.Instance);

        return await service.CreateAsync(
            new CreateEInvoiceRequest(
                SourcePdfPath: Source,
                Invoice: invoice,
                ContentMatchConfirmed: true,
                OutputDirectory: Output,
                Format: format),
            cancellationToken: TestContext.Current.CancellationToken);
    }

    private static Invoice Scenario(string key)
        => InvoiceScenarios.ByKey(key).Invoice with { BuyerReference = "04011000-12345-03" };

    private static Invoice SmallBusiness()
    {
        Invoice invoice = Scenario("01-dienstleistung-19");

        return invoice with
        {
            Seller = invoice.Seller with { VatId = null, SellerIdentifier = "LIEF-4711" },
            Lines = [.. invoice.Lines.Select(line => line with { VatCategory = VatCategory.Exempt, VatRate = 0m })],
            ExemptionReasons =
            [
                new VatExemptionReason(
                    VatCategory.Exempt, "Kein Ausweis von Umsatzsteuer, da Kleinunternehmer nach § 19 UStG", null),
            ],
        };
    }

    private void AssertNothingSaved()
        => Assert.False(Directory.Exists(Output) && Directory.GetFiles(Output).Length > 0);

    private static string Describe(CreateEInvoiceResult result)
        => string.Join(" | ", result.Report.Findings
            .Where(f => f.Severity == FindingSeverity.Error)
            .Select(f => $"{f.RuleId}: {f.Message} [{f.TechnicalDetail}]"));

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    /// <summary>Hängt an die geschriebene XML ein Leerzeichen an.</summary>
    private sealed class DamagingWorkspaceFactory : ITemporaryWorkspaceFactory
    {
        public ITemporaryWorkspace Create() => new DamagingWorkspace(new TemporaryWorkspaceFactory().Create());
    }

    private sealed class DamagingWorkspace(ITemporaryWorkspace inner) : ITemporaryWorkspace
    {
        public string Path => inner.Path;

        public Task<string> WriteAsync(
            string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
            => inner.WriteAsync(
                fileName,
                fileName.EndsWith(".xml", StringComparison.Ordinal) ? (byte[])[.. content.Span, 32] : content,
                cancellationToken);

        public void Dispose() => inner.Dispose();
    }
}
