using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Validation;

/// <summary>
/// Die Pflichtangaben der XRechnung (ER-040-FLD-01). Jede fehlende Angabe hält
/// eine XRechnung auf und lässt eine ZUGFeRD-Rechnung unberührt.
/// </summary>
public sealed class XRechnungRuleTests
{
    private const string ValidLeitwegId = "04011000-12345-03";

    private static readonly PostalAddress DeliveryPlace = new(null, null, "4020", "Linz", CountryCode.Parse("AT"));

    [Fact]
    public void EineVollständigeRechnungHatKeineXRechnungsbefunde()
        => Assert.Empty(XRechnungFindings(Complete()));

    public static TheoryData<string, string, Func<Invoice, Invoice>> MissingValues => new()
    {
        { "APP-XRE-001", "Seller.ContactName", i => i with { Seller = i.Seller with { ContactName = " " } } },
        { "APP-XRE-002", "Seller.ContactPhone", i => i with { Seller = i.Seller with { ContactPhone = null } } },
        { "APP-XRE-004", "Seller.Email", i => i with { Seller = i.Seller with { Email = null } } },
        {
            "APP-XRE-005", "Seller.Address.PostalCode",
            i => i with { Seller = i.Seller with { Address = i.Seller.Address with { PostalCode = null } } }
        },
        {
            "APP-XRE-006", "Seller.Address.City",
            i => i with { Seller = i.Seller with { Address = i.Seller.Address with { City = null } } }
        },
        {
            "APP-XRE-007", "Buyer.Address.PostalCode",
            i => i with { Buyer = i.Buyer with { Address = i.Buyer.Address with { PostalCode = null } } }
        },
        {
            "APP-XRE-008", "Buyer.Address.City",
            i => i with { Buyer = i.Buyer with { Address = i.Buyer.Address with { City = null } } }
        },
        { "APP-XRE-009", "Payment.BankAccount", i => i with { Payment = null } },
        { "APP-XRE-010", "Buyer.Email", i => i with { Buyer = i.Buyer with { Email = null } } },
        { "APP-XRE-011", "BuyerReference", i => i with { BuyerReference = null } },
        {
            "APP-XRE-013", "Seller.VatId",
            i => i with
            {
                Seller = i.Seller with { VatId = null, TaxNumber = null, LegalRegistrationId = "HRB 12345" },
            }
        },
        {
            "APP-XRE-016", "DeliveryAddress.PostalCode",
            i => i with { DeliveryAddress = DeliveryPlace with { PostalCode = null } }
        },
        {
            "APP-XRE-017", "DeliveryAddress.City",
            i => i with { DeliveryAddress = DeliveryPlace with { City = null } }
        },
        {
            "APP-XRE-014", "Payment.Terms",
            i => i with { Payment = i.Payment! with { Terms = "Zahlbar sofort\n#SKONTO 2 Prozent" } }
        },
    };

    [Theory]
    [MemberData(nameof(MissingValues))]
    public void EineFehlendeAngabeHältNurDieXRechnungAuf(
        string ruleId, string field, Func<Invoice, Invoice> change)
    {
        Invoice invoice = change(Complete());

        ValidationFinding finding = Assert.Single(XRechnungFindings(invoice), f => f.RuleId == ruleId);

        Assert.Equal(FindingSeverity.Error, finding.Severity);
        Assert.Equal(field, finding.FieldPath);
        Assert.NotNull(finding.NormRule);
        Assert.DoesNotContain(
            Validate(invoice, EInvoiceFormat.Zugferd).Findings,
            f => f.RuleId.StartsWith("APP-XRE", StringComparison.Ordinal));
    }

    [Fact]
    public void EineFalschePrüfzifferIstNurEineWarnung()
    {
        ValidationFinding finding = Assert.Single(
            XRechnungFindings(Complete() with { BuyerReference = "04011000-12345-04" }));

        Assert.Equal("APP-XRE-012", finding.RuleId);
        Assert.Equal(FindingSeverity.Warning, finding.Severity);
    }

    [Fact]
    public void EineAndereReferenzWirdNichtBeanstandet()
        => Assert.Empty(XRechnungFindings(Complete() with { BuyerReference = "Kostenstelle 4711" }));

    [Theory]
    [InlineData("12", true)]
    [InlineData("110", false)]
    [InlineData("+49 30 000000", false)]
    public void EineZuKurzeTelefonnummerIstEineWarnung(string phone, bool warns)
    {
        Invoice invoice = Complete();
        invoice = invoice with { Seller = invoice.Seller with { ContactPhone = phone } };

        Assert.Equal(
            warns,
            XRechnungFindings(invoice).Any(f =>
                f.RuleId == "APP-XRE-003" && f.Severity == FindingSeverity.Warning));
    }

    [Fact]
    public void EineSteuernummerGenügtAlsSteuerkennung()
    {
        Invoice invoice = Complete();
        invoice = invoice with { Seller = invoice.Seller with { VatId = null, LegalRegistrationId = "HRB 12345" } };

        Assert.Empty(XRechnungFindings(invoice));
    }

    // ------------------------------------------------------------- Entwurf

    [Fact]
    public void OhneEMailAdresseDientEineGültigeLeitwegIdAlsElektronischeAdresse()
    {
        InvoiceDraft draft = Draft(EInvoiceFormat.XRechnung, ValidLeitwegId, buyerEmail: "");

        draft.TryBuildInvoice(out Invoice? invoice);

        Assert.Equal(ValidLeitwegId, invoice!.Buyer.ElectronicAddress);
        Assert.Equal("0204", invoice.Buyer.ElectronicAddressScheme);

        ValidationFinding[] findings = XRechnungFindings(invoice);
        Assert.Contains(findings, f => f.RuleId == "APP-XRE-015" && f.Severity == FindingSeverity.Information);
        Assert.DoesNotContain(findings, f => f.RuleId == "APP-XRE-010");
    }

    [Theory]
    [InlineData(EInvoiceFormat.Zugferd, ValidLeitwegId, "")]
    [InlineData(EInvoiceFormat.XRechnung, "04011000-12345-04", "")]
    [InlineData(EInvoiceFormat.XRechnung, "Kostenstelle 4711", "")]
    [InlineData(EInvoiceFormat.XRechnung, ValidLeitwegId, "amt@example.invalid")]
    public void SonstBleibtDieElektronischeAdresseUnberührt(
        EInvoiceFormat format, string reference, string buyerEmail)
    {
        Draft(format, reference, buyerEmail).TryBuildInvoice(out Invoice? invoice);

        Assert.Null(invoice!.Buyer.ElectronicAddress);
        Assert.Null(invoice.Buyer.ElectronicAddressScheme);
    }

    [Fact]
    public void DasFormatWechselnÄndertKeineAngabe()
    {
        InvoiceDraft draft = Draft(EInvoiceFormat.Zugferd, ValidLeitwegId, "amt@example.invalid");
        draft.SellerContactName = "Rechnungsstelle";
        draft.TryBuildInvoice(out Invoice? before);

        draft.OutputFormat = EInvoiceFormat.XRechnung;
        draft.OutputFormat = EInvoiceFormat.Zugferd;
        draft.TryBuildInvoice(out Invoice? after);

        Assert.Equal(before!.Seller, after!.Seller);
        Assert.Equal(before.Buyer, after.Buyer);
        Assert.Equal(before.BuyerReference, after.BuyerReference);
        Assert.Equal(before.Lines, after.Lines);
    }

    // ---------------------------------------------------------- Hilfsmittel

    private static InvoiceDraft Draft(EInvoiceFormat format, string reference, string buyerEmail)
    {
        var draft = new InvoiceDraft
        {
            OutputFormat = format,
            InvoiceNumber = "RE-2026-0401",
            SellerName = "Musterbetrieb",
            BuyerName = "Beispielamt",
            BuyerCountry = "DE",
            BuyerEmail = buyerEmail,
            BuyerReference = reference,
        };

        InvoiceLineDraft line = draft.AddLine();
        line.Name = "Beratung";
        line.Quantity = "1";
        line.NetUnitPrice = "100";
        line.VatRate = "19";

        return draft;
    }

    private static Invoice Complete()
        => InvoiceScenarios.ByKey("01-dienstleistung-19").Invoice with { BuyerReference = ValidLeitwegId };

    private static ValidationFinding[] XRechnungFindings(Invoice invoice)
        => [.. Validate(invoice, EInvoiceFormat.XRechnung).Findings
            .Where(f => f.RuleId.StartsWith("APP-XRE", StringComparison.Ordinal))];

    private static ValidationReport Validate(Invoice invoice, EInvoiceFormat format)
        => new En16931RuleValidator().Validate(invoice, InvoiceCalculator.Calculate(invoice), format);
}
