using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Models;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Validation;

/// <summary>
/// Regeln zu Storno, Korrektur und Gutschrift (ER-050-TYP-01). Der schwerste
/// Fehler wäre eine Erstattung, die als Forderung ankommt.
/// </summary>
public sealed class InvoiceKindRuleTests
{
    [Theory]
    [InlineData(InvoiceKind.Invoice, 1)]
    [InlineData(InvoiceKind.Cancellation, -1)]
    [InlineData(InvoiceKind.Replacement, 1)]
    [InlineData(InvoiceKind.CreditNote, 1)]
    public void EinRichtigerBelegHatKeinenBefundZurArt(InvoiceKind kind, int quantity)
        => Assert.Empty(Findings(Create(kind, quantity)));

    [Theory]
    [InlineData(InvoiceKind.Cancellation, -1, "APP-KND-001", FindingSeverity.Error)]
    [InlineData(InvoiceKind.Replacement, 1, "APP-KND-001", FindingSeverity.Error)]
    [InlineData(InvoiceKind.CreditNote, 1, "APP-KND-002", FindingSeverity.Warning)]
    public void EinFehlenderVerweisWirdGemeldet(
        InvoiceKind kind, int quantity, string ruleId, FindingSeverity severity)
    {
        ValidationFinding finding = Assert.Single(
            Findings(Create(kind, quantity) with { PrecedingInvoice = null }));

        Assert.Equal(ruleId, finding.RuleId);
        Assert.Equal(severity, finding.Severity);
        Assert.Equal(
            nameof(InvoiceDraft.PrecedingInvoiceNumber), DraftFieldPaths.PropertyFor(finding.FieldPath));
    }

    [Theory]
    [InlineData(InvoiceKind.CreditNote, -1, "APP-KND-005")]
    [InlineData(InvoiceKind.Replacement, -1, "APP-KND-006")]
    [InlineData(InvoiceKind.Cancellation, 1, "APP-KND-007")]
    [InlineData(InvoiceKind.Invoice, -1, "APP-SUM-010")]
    public void EineVertauschteRichtungHältDieErzeugungAn(InvoiceKind kind, int quantity, string ruleId)
    {
        ValidationFinding finding = Assert.Single(Findings(Create(kind, quantity)));

        Assert.Equal(ruleId, finding.RuleId);
        Assert.Equal(FindingSeverity.Error, finding.Severity);
    }

    [Fact]
    public void EineBestätigteNachforderungIstErlaubt()
        => Assert.Empty(Findings(Create(InvoiceKind.Cancellation, 1) with { DemandsAdditionalPayment = true }));

    [Fact]
    public void DieselbeNummerIstEineWarnung()
    {
        Invoice invoice = Create(InvoiceKind.Cancellation, -1);
        invoice = invoice with { PrecedingInvoice = new InvoiceReference(invoice.InvoiceNumber) };

        ValidationFinding finding = Assert.Single(Findings(invoice));

        Assert.Equal("APP-KND-003", finding.RuleId);
        Assert.Equal(FindingSeverity.Warning, finding.Severity);
    }

    [Fact]
    public void EineJüngereUrsprünglicheRechnungIstEineWarnung()
    {
        Invoice invoice = Create(InvoiceKind.CreditNote, 1);
        invoice = invoice with
        {
            PrecedingInvoice = new InvoiceReference("RE-1", invoice.IssueDate.AddDays(1)),
        };

        Assert.Equal("APP-KND-004", Assert.Single(Findings(invoice)).RuleId);
    }

    [Fact]
    public void EinRabattDerDieErstattungVergrößertIstEineWarnung()
    {
        Invoice invoice = Create(InvoiceKind.Cancellation, -1) with
        {
            AllowancesAndCharges =
            [
                new DocumentAllowanceCharge(false, 10m, "Rabatt", VatCategory.StandardRate, 19m),
            ],
        };

        Assert.Equal("APP-KND-008", Assert.Single(Findings(invoice)).RuleId);
        Assert.Empty(Findings(invoice with
        {
            AllowancesAndCharges = [invoice.AllowancesAndCharges[0] with { IsCharge = true }],
        }));
    }

    [Fact]
    public void EinZurückgenommenerRabattDarfNichtGrößerSeinAlsDiePosition()
    {
        Invoice invoice = Create(InvoiceKind.Cancellation, -1);
        InvoiceLine line = invoice.Lines[0] with { ChargeAmount = 100.01m, ChargeReason = "Rabatt" };

        Assert.Contains(
            Validate(invoice with { Lines = [line, invoice.Lines[0] with { Number = 2 }] }).Findings,
            f => f.RuleId == "APP-LIN-011" && f.Severity == FindingSeverity.Error);
        Assert.DoesNotContain(
            Validate(invoice with { Lines = [line with { ChargeAmount = 100m }] }).Findings,
            f => f.RuleId == "APP-LIN-011");
    }

    /// <summary>
    /// BR-CO-25 verlangt auch hier eine Angabe. Nach einem Zahlungsziel des
    /// Kunden zu fragen wäre aber irreführend.
    /// </summary>
    [Fact]
    public void BeiDerGutschriftFragtDiePrüfungNachDerErstattung()
    {
        Invoice invoice = Create(InvoiceKind.CreditNote, 1);

        ValidationFinding finding = Assert.Single(
            Validate(invoice with { DueDate = null, Payment = null }).Findings,
            f => f.RuleId.StartsWith("APP-DOC-006", StringComparison.Ordinal));

        Assert.Contains("Erstattung", finding.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(
            Validate(invoice with { Payment = null }).Findings, f => f.RuleId == "APP-PAY-001");
    }

    /// <summary>Eine Erstattung ohne Zahlung ist nicht „zu viel gezahlt“.</summary>
    [Fact]
    public void EinStornoHatKeineWarnungZumGezahltenBetrag()
        => Assert.DoesNotContain(
            Validate(Create(InvoiceKind.Cancellation, -1)).Findings, f => f.RuleId == "APP-SUM-008");

    private static Invoice Create(InvoiceKind kind, decimal quantity)
    {
        Invoice invoice = InvoiceWordingTests.Create(kind, quantity);

        return invoice with
        {
            PrecedingInvoice = invoice.PrecedingInvoice is null ? null : new InvoiceReference("RE-1"),
        };
    }

    private static ValidationFinding[] Findings(Invoice invoice)
        => [.. Validate(invoice).Findings.Where(f => f.Severity != FindingSeverity.Information)];

    private static ValidationReport Validate(Invoice invoice)
        => new En16931RuleValidator().Validate(invoice, InvoiceCalculator.Calculate(invoice));
}
