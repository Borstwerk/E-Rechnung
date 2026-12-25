using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Rules;

/// <summary>
/// Regeln für Rabatt und Zuschläge auf die ganze Rechnung (ER-035-TOT-01).
/// </summary>
public sealed class DocumentAllowanceChargeRuleTests
{
    /// <summary>Eine Position mit 19 Prozent Umsatzsteuer.</summary>
    private static Invoice BaseInvoice => InvoiceScenarios.ByKey("01-dienstleistung-19").Invoice;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EineVollständigeAngabeWirdNichtBeanstandet(bool isCharge)
        => Assert.DoesNotContain(Check(Item(isCharge)), IsRelevant);

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, -5)]
    [InlineData(true, 0)]
    [InlineData(true, -5)]
    public void DerBetragMussPositivSein(bool isCharge, int amount)
        => AssertFinding(Item(isCharge) with { Amount = amount }, "APP-ACH-001", null);

    [Theory]
    [InlineData(false, "BR-33")]
    [InlineData(true, "BR-38")]
    public void DerGrundDarfNichtFehlen(bool isCharge, string normRule)
        => AssertFinding(Item(isCharge) with { Reason = " " }, "APP-ACH-002", normRule);

    [Theory]
    [InlineData(false, "BR-S-06")]
    [InlineData(true, "BR-S-07")]
    public void RegelbesteuerungBrauchtEinenSteuersatz(bool isCharge, string normRule)
        => AssertFinding(Item(isCharge) with { VatRate = 0m }, "APP-VAT-003", normRule);

    [Theory]
    [InlineData(false, "BR-E-06")]
    [InlineData(true, "BR-E-07")]
    public void SteuerfreiDuldetKeinenSteuersatz(bool isCharge, string normRule)
        => AssertFinding(Item(isCharge) with { VatCategory = VatCategory.Exempt }, "APP-VAT-005", normRule);

    [Fact]
    public void EinRabattDarfDenBetragDesSteuersatzesNichtÜbersteigen()
    {
        decimal net = InvoiceCalculator.Calculate(BaseInvoice).TaxBasisTotal;

        AssertFinding(Item(isCharge: false) with { Amount = net + 0.01m }, "APP-ACH-003", null);
        Assert.DoesNotContain(Check(Item(isCharge: false) with { Amount = net }), IsRelevant);
    }

    /// <summary>
    /// Die Rechnung kennt nur 19 Prozent. Ein Rabatt mit 7 Prozent ergäbe eine
    /// negative Steuer für einen Satz, den es sonst nicht gibt.
    /// </summary>
    [Fact]
    public void EinRabattMitFremdemSteuersatzWirdBeanstandet()
        => AssertFinding(Item(isCharge: false) with { VatRate = 7m }, "APP-ACH-003", null);

    [Fact]
    public void EinZuschlagMitAnderemSteuersatzIstZulässig()
        => Assert.DoesNotContain(Check(Item(isCharge: true) with { VatRate = 7m }), IsRelevant);

    /// <summary>BR-41 gilt je Position, BR-31 für die ganze Rechnung.</summary>
    [Fact]
    public void DerRabattJePositionNenntDieRichtigeNormregel()
    {
        Invoice invoice = BaseInvoice with
        {
            Lines = [BaseInvoice.Lines[0] with { AllowanceAmount = -1m }],
        };

        Assert.Equal("BR-41", Assert.Single(Validate(invoice), f => f.RuleId == "APP-LIN-008").NormRule);
    }

    private static DocumentAllowanceCharge Item(bool isCharge)
        => new(isCharge, 5m, isCharge ? "Versand" : "Rabatt", VatCategory.StandardRate, 19m);

    private static void AssertFinding(DocumentAllowanceCharge item, string ruleId, string? normRule)
    {
        ValidationFinding finding = Assert.Single(Check(item), f => f.RuleId == ruleId);

        Assert.Equal(FindingSeverity.Error, finding.Severity);
        Assert.Equal(normRule, finding.NormRule);
        Assert.StartsWith("AllowancesAndCharges[0]", finding.FieldPath, StringComparison.Ordinal);
    }

    private static bool IsRelevant(ValidationFinding finding)
        => finding.Severity == FindingSeverity.Error;

    private static IReadOnlyList<ValidationFinding> Check(DocumentAllowanceCharge item)
        => Validate(BaseInvoice with { AllowancesAndCharges = [item] });

    private static IReadOnlyList<ValidationFinding> Validate(Invoice invoice)
        => [.. new En16931RuleValidator().Validate(invoice, InvoiceCalculator.Calculate(invoice)).Findings];
}
