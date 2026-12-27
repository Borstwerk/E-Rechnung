using System.Runtime.Versioning;
using EInvoiceSender.Core.Calculation;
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
/// ER-050 – ebenso Storno, Gutschrift und Schlussrechnung.
/// ER-071 – ebenso Rechnungen mit 0 % Steuer.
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
        string file = await CreateAsync(EInvoiceFormat.Zugferd, Pdf(), AssertPricesAndDueDate);

        ValidationReport report = await fixture.RequireValidator()
            .ValidateAsync(file, TestContext.Current.CancellationToken);

        Assert.False(report.HasErrors, Describe(report));
        Assert.Contains(report.Findings, finding => finding.RuleId == "APP-EXT-000");
    }

    [Fact]
    public async Task DieErkannteRechnungErgibtEineGültigeXRechnung()
    {
        byte[] xml = await File.ReadAllBytesAsync(
            await CreateAsync(EInvoiceFormat.XRechnung, Pdf(), AssertPricesAndDueDate), TestContext.Current.CancellationToken);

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

    /// <summary>
    /// Ohne eine einzige Eingabe zu Art, Bezug oder Anzahlung entsteht aus der
    /// PDF eine Datei, die beide Prüfprogramme annehmen. Nur den Satz zur
    /// Erstattung trägt der Anwender bei einer Gutschrift selbst ein.
    /// </summary>
    [Theory]
    [InlineData("Stornorechnung", InvoiceKind.Cancellation, -1190.00, -1190.00)]
    [InlineData("Gutschrift", InvoiceKind.CreditNote, 1190.00, 1190.00)]
    [InlineData("Schlussrechnung", InvoiceKind.Invoice, 1190.00, 714.00)]
    [InlineData("Stornierte Schlussrechnung", InvoiceKind.Cancellation, -1190.00, -714.00)]
    public async Task ErkannteArtErgibtInBeidenFormatenEineGültigeDatei(
        string document, InvoiceKind kind, double gross, double payable)
    {
        byte[] pdf = KindPdf(document);
        string? refund = kind == InvoiceKind.CreditNote ? "Der Betrag wird auf Ihr Konto überwiesen." : null;

        string zugferd = await CreateAsync(EInvoiceFormat.Zugferd, pdf, AssertInvoice, refund);
        string xrechnung = await CreateAsync(EInvoiceFormat.XRechnung, pdf, AssertInvoice, refund);

        ValidationReport report = await fixture.RequireValidator()
            .ValidateAsync(zugferd, TestContext.Current.CancellationToken);
        Assert.False(report.HasErrors, Describe(report));
        Assert.Contains(report.Findings, finding => finding.RuleId == "APP-EXT-000");

        KositVerdict verdict = Assert.Single(await KositValidator.CheckAsync(
            fixture.RepositoryRoot,
            new Dictionary<string, byte[]>
            {
                ["erkannt"] = await File.ReadAllBytesAsync(xrechnung, TestContext.Current.CancellationToken),
            },
            TestContext.Current.CancellationToken)).Value;
        Assert.True(verdict.WasCheckedAsXRechnung);
        Assert.True(verdict.Accepted, string.Join(", ", verdict.Errors));

        void AssertInvoice(Invoice invoice)
        {
            Assert.Equal(kind, invoice.Kind);
            Assert.Equal("XX-2026-0007", invoice.InvoiceNumber);

            if (kind != InvoiceKind.Invoice)
            {
                Assert.Equal(new InvoiceReference("RE-2026-0301", new DateOnly(2026, 12, 1)), invoice.PrecedingInvoice);
            }

            InvoiceTotals totals = InvoiceCalculator.Calculate(invoice);
            Assert.Equal(((decimal)gross, (decimal)payable), (totals.GrandTotal, totals.DuePayableAmount));
        }
    }

    private static byte[] KindPdf(string document)
    {
        bool isNegative = document.StartsWith("Storn", StringComparison.Ordinal);
        bool hasPrepayment = document.EndsWith("chlussrechnung", StringComparison.Ordinal);
        string minus = isNegative ? "-" : string.Empty;
        string[] heading = document switch
        {
            "Schlussrechnung" => [document],
            "Gutschrift" => [document, "zur Rechnung RE-2026-0301 vom 01.12.2026"],
            _ => ["Stornorechnung", "zur Rechnung RE-2026-0301 vom 01.12.2026"],
        };

        return LayoutTablePdf.CreateInvoice(
            [
                "Musterbau Beispiel GmbH", .. heading, "Rechnungsnummer: XX-2026-0007",
                "Rechnungsdatum: 15.12.2026", "Leistungsdatum: 14.12.2026",
            ],
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75), TableColumn.Text("Menge", 230),
                TableColumn.Text("Einheit", 290), TableColumn.Money("Einzelpreis", 370, 420),
                TableColumn.Money("Gesamtpreis", 480, 535),
            ],
            [["1", "Montage", minus + "10", "Std.", "100,00", minus + "1.000,00"]],
            [
                ("Gesamt Netto", minus + "1.000,00 EUR"), ("Umsatzsteuer 19 %", minus + "190,00 EUR"),
                ("Gesamtbetrag", minus + "1.190,00 EUR"),
                .. hasPrepayment
                    ? new[]
                    {
                        ("abzgl. Anzahlung RE-2026-0250 vom 01.11.2026", "476,00 EUR"),
                        ("Zahlbetrag", minus + "714,00 EUR"),
                    }
                    : [],
            ],
            document == "Schlussrechnung" ? ["Zahlbar innerhalb von 14 Tagen."] : []);
    }

    /// <summary>
    /// Der genannte Grund bestimmt die Kategorie. Ohne Grund ist die Ausgabe
    /// gesperrt, bis der Anwender bei einer einzigen Position gewählt hat.
    /// </summary>
    [Theory]
    [InlineData("Steuerfreie innergemeinschaftliche Lieferung nach § 4 Nr. 1b, § 6a UStG", VatCategory.IntraCommunitySupply)]
    [InlineData("Steuerschuldnerschaft des Leistungsempfängers", VatCategory.ReverseCharge)]
    [InlineData("Steuerfreie Ausfuhrlieferung nach § 4 Nr. 1a, § 6 UStG", VatCategory.ExportOutsideEu)]
    [InlineData("Umsatzsteuer 0 %", VatCategory.ReverseCharge)]
    public async Task PositionenMitNullProzentErgebenInBeidenFormatenEineGültigeDatei(string note, VatCategory category)
    {
        byte[] pdf = LayoutTablePdf.CreateInvoice(
            ["Rechnung Nr. 2026-10001", "Datum: 15.12.2026"],
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
                TableColumn.Text("Menge", 250), TableColumn.Money("Einzelpreis", 320, 375),
                TableColumn.Text("USt.", 415), TableColumn.Money("Gesamt", 480, 520),
            ],
            [
                ["1", "Beratung", "4,5 Std.", "20,00", "0 %", "90,00"],
                ["2", "Reinigungsmittel", "1 Stk.", "17,00", "0 %", "17,00"],
            ],
            [("Gesamt Netto", "107,00"), ("Rechnungsbetrag", "107,00")],
            [note]);

        string zugferd = await CreateAsync(EInvoiceFormat.Zugferd, pdf, AssertInvoice, "Zahlbar innerhalb von 14 Tagen.", Complete);
        string xrechnung = await CreateAsync(EInvoiceFormat.XRechnung, pdf, AssertInvoice, "Zahlbar innerhalb von 14 Tagen.", Complete);

        ValidationReport report = await fixture.RequireValidator()
            .ValidateAsync(zugferd, TestContext.Current.CancellationToken);
        Assert.False(report.HasErrors, Describe(report));
        Assert.Contains(report.Findings, finding => finding.RuleId == "APP-EXT-000");

        KositVerdict verdict = Assert.Single(await KositValidator.CheckAsync(
            fixture.RepositoryRoot,
            new Dictionary<string, byte[]>
            {
                ["erkannt"] = await File.ReadAllBytesAsync(xrechnung, TestContext.Current.CancellationToken),
            },
            TestContext.Current.CancellationToken)).Value;
        Assert.True(verdict.WasCheckedAsXRechnung);
        Assert.True(verdict.Accepted, string.Join(", ", verdict.Errors));

        void Complete(InvoiceDraft draft)
        {
            (draft.BuyerCountry, draft.BuyerVatId) = category switch
            {
                VatCategory.IntraCommunitySupply => ("AT", "ATU13585627"),
                VatCategory.ExportOutsideEu => ("CH", string.Empty),
                _ => ("DE", "DE123456789"),
            };
            (draft.DeliveryCountry, draft.DeliveryPostalCode, draft.DeliveryCity) =
                category == VatCategory.IntraCommunitySupply ? ("AT", "1010", "Wien") : ("", "", "");

            if (draft.Lines[0].VatCategory == VatCategory.StandardRate)
            {
                Assert.True(draft.TryBuildInvoice(out Invoice? open).HasErrors
                    || new En16931RuleValidator().Validate(open!, InvoiceCalculator.Calculate(open!)).HasErrors);
                draft.Lines[0].VatCategory = category;

                // Das macht im Fenster das Formular nach jeder Änderung.
                draft.UpdateExemptionReasons();
            }
        }

        void AssertInvoice(Invoice invoice)
        {
            Assert.Equal(2, invoice.Lines.Count);
            Assert.All(invoice.Lines, line => Assert.Equal((category, 0m), (line.VatCategory, line.VatRate)));
        }
    }

    private static void AssertPricesAndDueDate(Invoice invoice)
    {
        Assert.Equal([0.1234m, 45.678m], invoice.Lines.Select(line => line.NetUnitPrice));
        Assert.Equal(new DateOnly(2027, 1, 14), invoice.DueDate);
    }

    private async Task<string> CreateAsync(
        EInvoiceFormat format, byte[] pdf, Action<Invoice> assert, string? paymentTerms = null,
        Action<InvoiceDraft>? complete = null)
    {
        await File.WriteAllBytesAsync(Source, pdf, TestContext.Current.CancellationToken);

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

        if (paymentTerms is not null)
        {
            draft.PaymentTerms = paymentTerms;
        }

        DraftPrefiller.Apply(draft, detection);
        complete?.Invoke(draft);

        ValidationReport built = draft.TryBuildInvoice(out Invoice? invoice);
        Assert.False(built.HasErrors, Describe(built));
        assert(invoice!);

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
                Source, invoice!, ContentMatchConfirmed: true, Path.Combine(_directory, "ausgabe"),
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
