using System.Text;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.Core.Tests.Validation;

/// <summary>ER-070-TAX-01 – innergemeinschaftliche Lieferung (Kategorie K) vom Formular bis zur XML.</summary>
public sealed class IntraCommunitySupplyTests
{
    /// <summary>
    /// Je Pflichtangabe: eigene Kennung, Feld und die Änderung, die sie weglässt.
    /// Dass das amtliche Regelwerk dasselbe verlangt, prüft
    /// <c>XRechnungReferenceTests</c> mit denselben Fällen.
    /// </summary>
    public static TheoryData<string, string, Func<Invoice, Invoice>> MissingValues => new()
    {
        { "APP-VAT-012", "ExemptionReasons", i => i with { ExemptionReasons = [] } },
        { "APP-VAT-015", "Buyer.VatId", i => i with { Buyer = i.Buyer with { VatId = null } } },
        {
            "APP-VAT-017", "Seller.VatId",
            i => i with { Seller = i.Seller with { VatId = null, LegalRegistrationId = "HRB 12345" } }
        },
        { "APP-VAT-018", "DeliveryDate", i => i with { DeliveryDate = null } },
        { "APP-VAT-019", "DeliveryAddress.Country", i => i with { DeliveryAddress = null } },
    };

    private static Invoice Complete => InvoiceScenarios.ByKey("16-innergemeinschaftlich").Invoice;

    [Fact]
    public void VollständigeRechnungHatKeinenBefund()
        => Assert.DoesNotContain(
            Validate(Complete).Findings, finding => finding.Severity != FindingSeverity.Information);

    [Theory]
    [MemberData(nameof(MissingValues))]
    public void JedePflichtangabeWirdVerlangtUndFührtZumFeld(
        string ruleId, string field, Func<Invoice, Invoice> change)
    {
        ValidationFinding finding = Assert.Single(Validate(change(Complete)).Findings, f => f.RuleId == ruleId);

        Assert.Equal(FindingSeverity.Error, finding.Severity);
        Assert.Equal(field, finding.FieldPath);
        Assert.StartsWith("BR-IC-", finding.NormRule, StringComparison.Ordinal);
        Assert.NotNull(DraftFieldPaths.PropertyFor(field));
    }

    [Fact]
    public void LeistungszeitraumGenügtStattDatum()
        => Assert.DoesNotContain(
            Validate(Complete with { DeliveryDate = null, BillingPeriodEnd = new DateOnly(2026, 3, 1) }).Findings,
            finding => finding.RuleId == "APP-VAT-018");

    [Theory]
    [InlineData("AT", "ATU12345678", "")]
    [InlineData("GR", "EL123456789", "")]
    [InlineData("GB", "XI123456789", "")]
    [InlineData("FR", "ATU12345678", "")]
    [InlineData("DE", "ATU12345678", "APP-VAT-020")]
    [InlineData("CH", "ATU12345678", "APP-VAT-020")]
    [InlineData("GB", "ATU12345678", "APP-VAT-020")]
    [InlineData("AT", "DE987654321", "APP-VAT-021")]
    [InlineData("AT", "CHE123456789", "APP-VAT-021")]
    [InlineData("GB", "GB123456789", "APP-VAT-020,APP-VAT-021")]
    public void UnpassendeLänderGebenEinenHinweisUndSperrenNichts(string country, string vatId, string expected)
    {
        ValidationReport report = Validate(Complete with
        {
            DeliveryAddress = new PostalAddress(null, null, "1", "Ort", CountryCode.Parse(country)),
            Buyer = Complete.Buyer with { VatId = vatId },
        });

        Assert.False(report.HasErrors);
        Assert.Equal(
            expected,
            string.Join(',', report.Findings.Where(f => f.Severity == FindingSeverity.Warning).Select(f => f.RuleId)));
    }

    [Fact]
    public void DieEuHatSiebenundzwanzigMitglieder()
        => Assert.Equal(27, CountryCodeList.All.Count(country => CountryCodeList.IsEuMember(country.Code)));

    // --------------------------------------------------------------- Formular

    [Fact]
    public void LieferlandFolgtDemKäuferBisZurEigenenAuswahl()
    {
        var draft = new InvoiceDraft { BuyerCountry = "AT" };

        Assert.Equal("AT", draft.DeliveryCountry);
        Assert.NotEqual(FieldOrigin.Manual, draft.OriginOf(nameof(draft.DeliveryCountry)));
        Assert.Equal(FieldOrigin.Manual, draft.OriginOf(nameof(draft.BuyerCountry)));

        draft.Prefill(d => d.BuyerCountry = "NL");

        Assert.Equal("NL", draft.DeliveryCountry);

        draft.DeliveryCountry = "FR";
        draft.BuyerCountry = "BE";

        Assert.Equal("FR", draft.DeliveryCountry);

        draft.Reset();
        draft.BuyerCountry = "IT";

        Assert.Equal("IT", draft.DeliveryCountry);
    }

    [Fact]
    public void OhneKStehtKeinLieferortInDerRechnung()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.ExportOutsideEu);
        draft.OutputFormat = EInvoiceFormat.XRechnung;
        draft.DeliveryCountry = "FR";
        draft.DeliveryCity = "Paris";

        Assert.False(draft.HasIntraCommunitySupply);
        Assert.Null(Build(draft).DeliveryAddress);
    }

    [Fact]
    public void AuchEinZuschlagMitKBrauchtDasLieferland()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.StandardRate);
        draft.AllowancesAndCharges.Add(new AllowanceChargeDraft
        {
            IsCharge = true,
            Amount = "10,00",
            Reason = "Versand",
            VatCategory = VatCategory.IntraCommunitySupply,
        });

        Assert.True(draft.HasIntraCommunitySupply);
        Assert.NotNull(Build(draft).DeliveryAddress);
    }

    /// <summary>Was das Formular bei ZUGFeRD nicht zeigt, geht auch nicht unbemerkt hinaus.</summary>
    [Theory]
    [InlineData(EInvoiceFormat.Zugferd, null, null)]
    [InlineData(EInvoiceFormat.XRechnung, "4020", "Linz")]
    public void OrtGehtNurInDieXRechnung(EInvoiceFormat format, string? postalCode, string? city)
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.IntraCommunitySupply);
        draft.OutputFormat = format;
        draft.DeliveryPostalCode = " 4020 ";
        draft.DeliveryCity = "Linz";

        Assert.Equal(
            new PostalAddress(null, null, postalCode, city, CountryCode.Parse("AT")), Build(draft).DeliveryAddress);
    }

    /// <summary>Das Schema schreibt die Reihenfolge vor: erst der Ort, dann das Datum.</summary>
    [Fact]
    public void LieferortStehtVorDemLieferdatum()
    {
        string xml = Encoding.UTF8.GetString(
            new CiiInvoiceWriter().Write(Complete, InvoiceCalculator.Calculate(Complete)));

        Assert.True(
            xml.IndexOf("<ram:ShipToTradeParty>", StringComparison.Ordinal) is > 0 and var place
            && place < xml.IndexOf("<ram:ActualDeliverySupplyChainEvent>", StringComparison.Ordinal));
    }

    private static Invoice Build(InvoiceDraft draft)
    {
        Assert.False(draft.TryBuildInvoice(out Invoice? invoice).HasErrors);

        return Assert.IsType<Invoice>(invoice);
    }

    private static ValidationReport Validate(Invoice invoice)
        => new En16931RuleValidator().Validate(invoice, InvoiceCalculator.Calculate(invoice));
}
