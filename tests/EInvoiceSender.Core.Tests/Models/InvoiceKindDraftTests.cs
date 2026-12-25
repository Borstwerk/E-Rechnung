using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Models;

/// <summary>Die Art der Rechnung im Formular (ER-050-TYP-01).</summary>
public sealed class InvoiceKindDraftTests
{
    [Theory]
    [InlineData(InvoiceKind.Invoice, InvoiceTypeCode.CommercialInvoice, false)]
    [InlineData(InvoiceKind.Cancellation, InvoiceTypeCode.CorrectedInvoice, false)]
    [InlineData(InvoiceKind.Replacement, InvoiceTypeCode.CorrectedInvoice, true)]
    [InlineData(InvoiceKind.CreditNote, InvoiceTypeCode.CreditNote, false)]
    public void JedeAuswahlErgibtIhrenCodeUndBleibtErkennbar(
        InvoiceKind kind, InvoiceTypeCode code, bool replaces)
    {
        InvoiceDraft draft = Draft(kind);

        Invoice invoice = Build(draft);

        Assert.Equal(code, invoice.TypeCode);
        Assert.Equal(replaces, invoice.ReplacesPrecedingInvoice);
        Assert.Equal(kind, invoice.Kind);
    }

    [Fact]
    public void EinNeuesFormularIstEineGewöhnlicheRechnungOhneVerweis()
    {
        var draft = new InvoiceDraft();

        Assert.Equal(InvoiceKind.Invoice, draft.Kind);
        Assert.Empty(draft.PrecedingInvoiceNumber);
        Assert.Null(draft.PrecedingInvoiceDate);
        Assert.False(draft.DemandsAdditionalPayment);
    }

    [Fact]
    public void OhneAuswahlEntstehtKeineRechnung()
    {
        InvoiceDraft draft = Draft(InvoiceKind.Invoice);
        draft.Kind = null;

        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        Assert.Null(invoice);
        ValidationFinding finding = Assert.Single(report.Findings);
        Assert.Equal("APP-EDT-040", finding.RuleId);
        Assert.Equal(FindingSeverity.Error, finding.Severity);
        Assert.Equal(nameof(draft.Kind), DraftFieldPaths.PropertyFor(finding.FieldPath));
    }

    [Fact]
    public void DerVerweisWirdOhneRandleerzeichenÜbernommen()
    {
        InvoiceDraft draft = Draft(InvoiceKind.Cancellation);
        draft.PrecedingInvoiceNumber = " RE-1 ";
        draft.PrecedingInvoiceDate = new DateOnly(2026, 12, 1);

        Assert.Equal(new InvoiceReference("RE-1", new DateOnly(2026, 12, 1)), Build(draft).PrecedingInvoice);
    }

    /// <summary>
    /// Die Felder sind bei einer gewöhnlichen Rechnung ausgeblendet. Was dort
    /// noch steht, darf nicht ungesehen in die Datei.
    /// </summary>
    [Fact]
    public void EineGewöhnlicheRechnungVerliertDenAusgeblendetenVerweis()
    {
        InvoiceDraft draft = Draft(InvoiceKind.Cancellation);
        draft.PrecedingInvoiceNumber = "RE-1";
        draft.DemandsAdditionalPayment = true;
        draft.Kind = InvoiceKind.Invoice;

        Invoice invoice = Build(draft);

        Assert.Null(invoice.PrecedingInvoice);
        Assert.False(invoice.DemandsAdditionalPayment);
    }

    [Fact]
    public void DieBestätigungGiltNurFürDieTeilkorrektur()
    {
        InvoiceDraft draft = Draft(InvoiceKind.Cancellation);
        draft.DemandsAdditionalPayment = true;
        Assert.True(Build(draft).DemandsAdditionalPayment);

        draft.Kind = InvoiceKind.Replacement;
        Assert.False(Build(draft).DemandsAdditionalPayment);
    }

    /// <summary>Wer Geld zurückbekommt, hat kein Zahlungsziel.</summary>
    [Theory]
    [InlineData(InvoiceKind.Cancellation)]
    [InlineData(InvoiceKind.CreditNote)]
    public void BeiEinerErstattungEntstehtKeinFälligkeitsdatumAusDerVorgabe(InvoiceKind kind)
    {
        var draft = new InvoiceDraft { IssueDate = new DateOnly(2026, 12, 1) };
        draft.ConfigureDefaultPaymentTermDays(14);
        Assert.Equal(new DateOnly(2026, 12, 15), draft.DueDate);

        draft.Kind = kind;
        Assert.Null(draft.DueDate);

        draft.Kind = InvoiceKind.Replacement;
        Assert.Equal(new DateOnly(2026, 12, 15), draft.DueDate);
    }

    [Fact]
    public void EinSelbstEingetragenesFälligkeitsdatumBleibt()
    {
        var draft = new InvoiceDraft { IssueDate = new DateOnly(2026, 12, 1) };
        draft.DueDate = new DateOnly(2026, 12, 20);

        draft.Kind = InvoiceKind.CreditNote;

        Assert.Equal(new DateOnly(2026, 12, 20), draft.DueDate);
    }

    /// <summary>−100 € mit 10 € Rabatt sind −90 €, nicht −110 €.</summary>
    [Theory]
    [InlineData("10")]
    [InlineData("-10")]
    public void EinRabattWirdMitDerMinusmengeZurückgenommen(string allowance)
    {
        InvoiceDraft draft = Draft(InvoiceKind.Cancellation);
        draft.Lines[0].Quantity = "-1";
        draft.Lines[0].AllowanceAmount = allowance;

        InvoiceLine line = Assert.Single(Build(draft).Lines);

        Assert.Equal(0m, line.AllowanceAmount);
        Assert.Null(line.AllowanceReason);
        Assert.Equal(10m, line.ChargeAmount);
        Assert.Equal("Rabatt", line.ChargeReason);
        Assert.Equal(-90m, draft.TryCalculateTotals()!.LineTotal);
    }

    [Fact]
    public void EinRabattMitPositiverMengeBleibtEinRabatt()
    {
        InvoiceDraft draft = Draft(InvoiceKind.Invoice);
        draft.Lines[0].AllowanceAmount = "10";

        InvoiceLine line = Assert.Single(Build(draft).Lines);

        Assert.Equal(10m, line.AllowanceAmount);
        Assert.Equal(0m, line.ChargeAmount);
        Assert.Null(line.ChargeReason);
    }

    internal static InvoiceDraft Draft(InvoiceKind kind)
    {
        var draft = new InvoiceDraft
        {
            InvoiceNumber = "K-1",
            IssueDate = new DateOnly(2026, 12, 20),
            Kind = kind,
            SellerName = "Musterbetrieb",
            BuyerName = "Beispielkunde",
            BuyerCountry = "DE",
        };
        InvoiceLineDraft line = draft.AddLine();
        line.Name = "Beratung";
        line.Quantity = "1";
        line.NetUnitPrice = "100";
        line.VatRate = "19";

        return draft;
    }

    internal static Invoice Build(InvoiceDraft draft)
    {
        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        Assert.False(report.HasErrors);

        return invoice!;
    }
}
