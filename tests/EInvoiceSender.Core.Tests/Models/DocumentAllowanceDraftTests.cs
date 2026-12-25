using System.Text;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.Core.Tests.Models;

/// <summary>
/// Rabatt und Zuschläge auf die ganze Rechnung im Entwurf (ER-035-TOT-01).
/// </summary>
public sealed class DocumentAllowanceDraftTests
{
    [Fact]
    public void RabattUndVersandGehenInSummenUndXmlEin()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.StandardRate);
        Add(draft, isCharge: false, "10,00", "Treuerabatt");
        Add(draft, isCharge: true, "5,90", "Versand");

        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        Assert.False(report.HasErrors, Describe(report));

        InvoiceTotals totals = InvoiceCalculator.Calculate(invoice!);

        Assert.Equal(100.00m, totals.LineTotal);
        Assert.Equal(10.00m, totals.AllowanceTotal);
        Assert.Equal(5.90m, totals.ChargeTotal);
        Assert.Equal(95.90m, totals.TaxBasisTotal);
        Assert.Equal(18.22m, totals.TaxTotal);
        Assert.Equal(114.12m, totals.GrandTotal);
        Assert.Equal(totals.GrandTotal, draft.TryCalculateTotals()?.GrandTotal);

        string xml = Encoding.UTF8.GetString(new CiiInvoiceWriter().Write(invoice!, totals));

        Assert.Contains("<ram:Reason>Treuerabatt</ram:Reason>", xml, StringComparison.Ordinal);
        Assert.Contains("<ram:Reason>Versand</ram:Reason>", xml, StringComparison.Ordinal);
    }

    [Fact]
    public void EineNeueZeileÜbernimmtDieGemeinsameSteuerDerPositionen()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.Exempt);

        AllowanceChargeDraft item = draft.AddAllowanceCharge(isCharge: true);

        Assert.Equal(VatCategory.Exempt, item.VatCategory);
        Assert.Equal("0", item.VatRate);
        Assert.True(item.IsCharge);
        Assert.Empty(item.Amount);
        Assert.Empty(item.Reason);
        Assert.Same(item, Assert.Single(draft.AllowancesAndCharges));
    }

    [Fact]
    public void EinNeuerRabattTrägtDenGrundRabatt()
        => Assert.Equal("Rabatt", new InvoiceDraft().AddAllowanceCharge(isCharge: false).Reason);

    [Theory]
    [InlineData("19", "7")]
    [InlineData("19", "")]
    [InlineData("", "")]
    public void OhneGemeinsameSteuerWirdKeinSatzVorgeschlagen(string first, string second)
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(
            VatCategory.StandardRate, withStandardRateLine: true);
        draft.Lines[0].VatRate = first;
        draft.Lines[1].VatRate = second;

        Assert.Empty(draft.AddAllowanceCharge(isCharge: false).VatRate);
    }

    [Fact]
    public void GleicheSätzeInVerschiedenerSchreibweiseGeltenAlsGemeinsam()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(
            VatCategory.StandardRate, withStandardRateLine: true);
        draft.Lines[1].VatRate = "19,00";

        Assert.Equal("19", draft.AddAllowanceCharge(isCharge: false).VatRate);
    }

    [Fact]
    public void OhnePositionenWirdKeinSatzVorgeschlagen()
        => Assert.Empty(new InvoiceDraft().AddAllowanceCharge(isCharge: false).VatRate);

    /// <summary>
    /// Ein unlesbarer Betrag wurde vorher ohne Meldung zu 0. Die Rechnung wäre
    /// ohne den Rabatt hinausgegangen.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("zehn")]
    [InlineData("1.234,56")]
    public void EinFehlenderOderUnlesbarerBetragWirdGemeldet(string amount)
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.StandardRate);
        Add(draft, isCharge: false, amount, "Rabatt");

        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        Assert.Null(invoice);
        Assert.Contains(report.Findings, f => f.RuleId == "APP-EDT-026"
            && f.FieldPath == "AllowancesAndCharges[0].Amount");
        Assert.Null(draft.TryCalculateTotals());
    }

    [Theory]
    [InlineData("")]
    [InlineData("neunzehn")]
    public void EinFehlenderOderUnlesbarerSteuersatzWirdGemeldet(string rate)
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.StandardRate);
        Add(draft, isCharge: true, "5,90", "Versand").VatRate = rate;

        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        Assert.Null(invoice);
        Assert.Contains(report.Findings, f => f.RuleId == "APP-EDT-027");
    }

    /// <summary>
    /// Ist nur der Versand steuerfrei, braucht die Rechnung trotzdem eine
    /// Begründung. Das Feld dafür muss erscheinen.
    /// </summary>
    [Fact]
    public void AuchEinSteuerfreierZuschlagBrauchtEineBegründung()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.StandardRate);
        AllowanceChargeDraft item = Add(draft, isCharge: true, "5,90", "Versand");
        item.VatRate = string.Empty;
        item.VatCategory = VatCategory.Exempt;

        draft.UpdateExemptionReasons();

        Assert.Equal("0", item.VatRate);
        Assert.Equal(VatCategory.Exempt, Assert.Single(draft.ExemptionReasons).Category);
    }

    private static AllowanceChargeDraft Add(
        InvoiceDraft draft, bool isCharge, string amount, string reason)
    {
        AllowanceChargeDraft item = draft.AddAllowanceCharge(isCharge);
        item.Amount = amount;
        item.Reason = reason;

        return item;
    }

    private static string Describe(ValidationReport report)
        => string.Join(" | ", report.Findings.Select(f => $"{f.RuleId}: {f.Message}"));
}
