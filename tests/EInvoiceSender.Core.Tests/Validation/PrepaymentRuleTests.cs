using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Validation;

/// <summary>Regeln zu Anzahlungen (ER-050-PAY-01).</summary>
public sealed class PrepaymentRuleTests
{
    [Theory]
    [InlineData("14-schlussrechnung")]
    [InlineData("15-storno-schlussrechnung")]
    public void RichtigeAnzahlungenHabenKeinenBefund(string key)
        => Assert.Empty(Findings(InvoiceScenarios.ByKey(key).Invoice));

    [Theory]
    [InlineData(0, 19, 0, "APP-PRE-001", FindingSeverity.Error)]
    [InlineData(-400, 19, -76, "APP-PRE-002", FindingSeverity.Error)]
    [InlineData(400, 19, 77, "APP-PRE-003", FindingSeverity.Warning)]
    [InlineData(400, 16, 64, "APP-PRE-004", FindingSeverity.Warning)]
    public void EineFalscheAnzahlungWirdGemeldet(
        int net, int rate, int tax, string ruleId, FindingSeverity severity)
    {
        Invoice invoice = With(new Prepayment(net, rate, tax));

        ValidationFinding finding = Assert.Single(Findings(invoice), f => f.RuleId == ruleId);

        Assert.Equal(severity, finding.Severity);
    }

    [Fact]
    public void BeimStornoMussAuchDieAnzahlungNegativSein()
    {
        Invoice storno = InvoiceScenarios.ByKey("15-storno-schlussrechnung").Invoice with
        {
            Prepayments = [new Prepayment(400m, 19m, 76m)],
            PaidAmount = 476m,
        };

        Assert.Contains(Findings(storno), f => f.RuleId == "APP-PRE-002");
    }

    [Theory]
    [InlineData(76.05, false)]
    [InlineData(76.06, true)]
    [InlineData(75.95, false)]
    [InlineData(75.94, true)]
    public void EinigeCentRundungSindErlaubt(double tax, bool warns)
        => Assert.Equal(
            warns, Findings(With(new Prepayment(400m, 19m, (decimal)tax))).Any(f => f.RuleId == "APP-PRE-003"));

    [Fact]
    public void DieSummeMussZumGezahltenBetragPassen()
        => Assert.Contains(
            Findings(With(new Prepayment(400m, 19m, 76m)) with { PaidAmount = 475m }),
            f => f.RuleId == "APP-PRE-005" && f.Severity == FindingSeverity.Error);

    [Fact]
    public void EineZuHoheAnzahlungIstEineWarnung()
        => Assert.Contains(
            Findings(With(new Prepayment(4000m, 19m, 760m))),
            f => f.RuleId == "APP-SUM-008" && f.Severity == FindingSeverity.Warning);

    private static Invoice With(Prepayment prepayment)
        => InvoiceScenarios.ByKey("14-schlussrechnung").Invoice with
        {
            Prepayments = [prepayment],
            PaidAmount = prepayment.GrossAmount,
        };

    private static ValidationFinding[] Findings(Invoice invoice)
        => [.. new En16931RuleValidator()
            .Validate(invoice, InvoiceCalculator.Calculate(invoice)).Findings
            .Where(f => f.RuleId.StartsWith("APP-PRE", StringComparison.Ordinal)
                        || f.RuleId.StartsWith("APP-SUM", StringComparison.Ordinal))];
}
