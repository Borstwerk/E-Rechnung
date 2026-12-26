using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Tests.Validation;
using EInvoiceSender.Core.Validation;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.IntegrationTests;

/// <summary>
/// Die erzeugte XRechnung gegen die amtlichen Prüfwerkzeuge (ER-040-XML-01).
///
/// Belegt werden zwei Richtungen: Gültige Rechnungen bestehen, und zu jeder
/// Pflichtangabe, die die Anwendung selbst prüft, lehnt der KoSIT-Validator die
/// unvollständige Datei mit genau der genannten Regel ab. Ohne die zweite
/// Richtung könnten die eigenen Prüfungen an der Wirklichkeit vorbeigehen.
/// </summary>
[Collection(ExternalValidatorTestGroup.Name)]
public sealed class XRechnungReferenceTests(ExternalValidatorFixture fixture)
{
    private const string LeitwegIdOfBuyer = "04011000-12345-03";

    private static readonly CiiInvoiceWriter Writer = new(EInvoiceFormat.XRechnung);

    [Fact]
    public async Task GültigeRechnungenNimmtDerKositValidatorAn()
    {
        Dictionary<string, Invoice> invoices = ValidInvoices();

        IReadOnlyDictionary<string, KositVerdict> verdicts = await KositValidator.CheckAsync(
            fixture.RepositoryRoot,
            invoices.ToDictionary(entry => entry.Key, entry => Write(entry.Value)),
            TestContext.Current.CancellationToken);

        string[] problems =
        [
            .. verdicts
                .Where(v => !v.Value.WasCheckedAsXRechnung || !v.Value.Accepted
                            || v.Value.Errors.Count > 0 || v.Value.Warnings.Count > 0)
                .Select(v => $"{v.Key}: Szenario {v.Value.Scenario}, angenommen {v.Value.Accepted}, "
                             + $"Fehler [{string.Join(", ", v.Value.Errors)}], "
                             + $"Warnungen [{string.Join(", ", v.Value.Warnings)}]"),
        ];

        Assert.True(problems.Length == 0, string.Join(Environment.NewLine, problems));

        // Dieselben Rechnungen hält auch die eigene Prüfung nicht auf.
        Assert.All(invoices, entry => Assert.False(OwnReport(entry.Value).HasErrors, entry.Key));
    }

    [Fact]
    public Task JedeGeprüftePflichtangabeLehntAuchDerKositValidatorAb()
        => AssertRejectedAsync("01-dienstleistung-19", XRechnungRuleTests.MissingValues);

    /// <summary>ER-070-TAX-01: dasselbe für die innergemeinschaftliche Lieferung.</summary>
    [Fact]
    public Task JedePflichtangabeDerInnergemeinschaftlichenLieferungLehntAuchDerKositValidatorAb()
        => AssertRejectedAsync("16-innergemeinschaftlich", IntraCommunitySupplyTests.MissingValues);

    private async Task AssertRejectedAsync(
        string scenario, TheoryData<string, string, Func<Invoice, Invoice>> missingValues)
    {
        Invoice complete = Prepare(InvoiceScenarios.ByKey(scenario).Invoice);

        var cases = missingValues
            .Select(row => (RuleId: row.Data.Item1, Invoice: row.Data.Item3(complete)))
            .ToDictionary(
                entry => entry.RuleId,
                entry => (entry.Invoice, NormRule: OwnReport(entry.Invoice).Findings
                    .Single(f => f.RuleId == entry.RuleId).NormRule!));

        IReadOnlyDictionary<string, KositVerdict> verdicts = await KositValidator.CheckAsync(
            fixture.RepositoryRoot,
            cases.ToDictionary(entry => entry.Key, entry => Write(entry.Value.Invoice)),
            TestContext.Current.CancellationToken);

        string[] problems =
        [
            .. cases
                .Where(entry => verdicts[entry.Key] is var verdict
                                && (!verdict.WasCheckedAsXRechnung || verdict.Accepted
                                    || !verdict.Errors.Contains(entry.Value.NormRule)))
                .Select(entry => $"{entry.Key}: erwartet {entry.Value.NormRule}, angenommen "
                                 + $"{verdicts[entry.Key].Accepted}, gemeldet "
                                 + $"[{string.Join(", ", verdicts[entry.Key].Errors)}]"),
        ];

        Assert.NotEmpty(cases);
        Assert.True(problems.Length == 0, string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [InlineData("01-dienstleistung-19")]
    [InlineData("03-mehrere-saetze")]
    [InlineData("05-rabatt")]
    [InlineData("16-innergemeinschaftlich")]
    [InlineData("kleinunternehmer")]
    public async Task AuchMustangNimmtDieRechnungenAn(string key)
    {
        string path = Path.Combine(Path.GetTempPath(), $"borstwerk-xrechnung-{Guid.NewGuid():N}.xml");
        await File.WriteAllBytesAsync(path, Write(ValidInvoices()[key]), TestContext.Current.CancellationToken);

        try
        {
            ValidationReport report = await fixture.RequireValidator()
                .ValidateAsync(path, TestContext.Current.CancellationToken);

            Assert.False(
                report.HasErrors,
                string.Join(" | ", report.Findings.Select(f => $"{f.RuleId}: {f.Message} [{f.TechnicalDetail}]")));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// Alle gültigen Szenarien, dazu der Kleinunternehmer und ein Käufer, der
    /// nur über seine Leitweg-ID erreichbar ist.
    /// </summary>
    private static Dictionary<string, Invoice> ValidInvoices()
    {
        Dictionary<string, Invoice> invoices = InvoiceScenarios.All
            .Where(scenario => scenario.ExpectedToBeValid)
            .ToDictionary(scenario => scenario.Key, scenario => Prepare(scenario.Invoice));

        Invoice simple = invoices["01-dienstleistung-19"];

        invoices["kleinunternehmer"] = simple with
        {
            Seller = simple.Seller with { VatId = null, SellerIdentifier = "LIEF-4711" },
            Lines = [.. simple.Lines.Select(line => line with { VatCategory = VatCategory.Exempt, VatRate = 0m })],
            ExemptionReasons =
            [
                new VatExemptionReason(
                    VatCategory.Exempt, "Kein Ausweis von Umsatzsteuer, da Kleinunternehmer nach § 19 UStG", null),
            ],
        };

        Invoice delivery = invoices["16-innergemeinschaftlich"];

        invoices["innergemeinschaftliche-gutschrift"] = delivery with
        {
            TypeCode = InvoiceTypeCode.CreditNote,
            PrecedingInvoice = new InvoiceReference("RE-2026-0099", new DateOnly(2026, 3, 1)),
            DueDate = null,
        };

        // Die Vorsilbe XI für Nordirland muss auch das amtliche Regelwerk annehmen.
        invoices["lieferung-nach-nordirland"] = delivery with
        {
            Buyer = delivery.Buyer with { VatId = "XI123456789" },
            DeliveryAddress = delivery.DeliveryAddress! with
            {
                PostalCode = "BT1 5GS",
                City = "Belfast",
                Country = CountryCode.Parse("GB"),
            },
        };

        invoices["nur-leitweg-id"] = simple with
        {
            Buyer = simple.Buyer with
            {
                Email = null,
                ElectronicAddress = LeitwegIdOfBuyer,
                ElectronicAddressScheme = LeitwegId.ElectronicAddressScheme,
            },
        };

        return invoices;
    }

    private static Invoice Prepare(Invoice invoice) => invoice with { BuyerReference = LeitwegIdOfBuyer };

    private static byte[] Write(Invoice invoice) => Writer.Write(invoice, InvoiceCalculator.Calculate(invoice));

    private static ValidationReport OwnReport(Invoice invoice)
        => new En16931RuleValidator().Validate(
            invoice, InvoiceCalculator.Calculate(invoice), EInvoiceFormat.XRechnung);
}
