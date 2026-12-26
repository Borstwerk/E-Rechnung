using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Models;

/// <summary>
/// Prüft die Begründung der Steuerbefreiung im Eingabeformular
/// (ER-032-TAX-01).
///
/// **Der Fehler:** Schritt 2 bot steuerfreie Kategorien an, die Regelprüfung
/// verlangte dazu eine Begründung, und das Formular hatte kein Feld dafür. Eine
/// Rechnung ohne Umsatzsteuer ließ sich deshalb nicht erzeugen.
/// </summary>
public sealed class ExemptionReasonDraftTests
{
    [Fact]
    public void AuswählbarSindNurKategorienMitGültigemErgebnis()
        => Assert.Equal(
            [
                VatCategory.StandardRate, VatCategory.ZeroRated, VatCategory.Exempt,
                VatCategory.ReverseCharge, VatCategory.IntraCommunitySupply, VatCategory.ExportOutsideEu,
            ],
            CodeValues.SelectableVatCategories);

    [Theory]
    [InlineData(VatCategory.StandardRate)]
    [InlineData(VatCategory.ZeroRated)]
    public void OhneSteuerbefreiungGibtEsKeineBegründung(VatCategory category)
    {
        InvoiceDraft draft = DraftWith(category);

        Assert.Empty(draft.ExemptionReasons);
    }

    [Theory]
    [InlineData(VatCategory.Exempt, "")]
    [InlineData(VatCategory.ReverseCharge, "Steuerschuldnerschaft des Leistungsempfängers")]
    [InlineData(VatCategory.IntraCommunitySupply, "Steuerfreie innergemeinschaftliche Lieferung")]
    [InlineData(VatCategory.ExportOutsideEu, "Steuerfreie Ausfuhrlieferung")]
    public void EineSteuerfreieKategorieVerlangtGenauEineBegründung(VatCategory category, string expected)
    {
        InvoiceDraft draft = DraftWith(category, category);

        ExemptionReasonDraft reason = Assert.Single(draft.ExemptionReasons);
        Assert.Equal(category, reason.Category);
        Assert.Equal(expected, reason.Reason);
    }

    [Fact]
    public void MehrereKategorienErhaltenJeEineBegründung()
    {
        InvoiceDraft draft = DraftWith(
            VatCategory.StandardRate, VatCategory.ReverseCharge, VatCategory.Exempt);

        Assert.Equal(
            [VatCategory.Exempt, VatCategory.ReverseCharge],
            draft.ExemptionReasons.Select(r => r.Category).Order());
    }

    [Fact]
    public void KleinunternehmerStehtBeiSteuerbefreitZurAuswahl()
    {
        ExemptionReasonDraft reason = Assert.Single(DraftWith(VatCategory.Exempt).ExemptionReasons);

        Assert.Equal(["Steuerbefreiung für Kleinunternehmer (§ 19 UStG)"], reason.Suggestions);
        Assert.Equal("Begründung für E – steuerbefreit", reason.Label);
    }

    /// <summary>Eigener Text bleibt stehen, solange die Kategorie vorkommt.</summary>
    [Fact]
    public void EingetragenerTextBleibtBeiWeiterenÄnderungenStehen()
    {
        InvoiceDraft draft = DraftWith(VatCategory.ReverseCharge, VatCategory.StandardRate);
        Assert.Single(draft.ExemptionReasons).Reason = "Eigener Text";

        draft.Lines[1].VatCategory = VatCategory.ReverseCharge;
        draft.Lines.RemoveAt(0);
        draft.UpdateExemptionReasons();

        Assert.Equal("Eigener Text", Assert.Single(draft.ExemptionReasons).Reason);
    }

    [Fact]
    public void EineNichtMehrVerwendeteKategorieVerliertIhreBegründung()
    {
        InvoiceDraft draft = DraftWith(VatCategory.Exempt);

        draft.Lines[0].VatCategory = VatCategory.StandardRate;
        draft.UpdateExemptionReasons();

        Assert.Empty(draft.ExemptionReasons);
    }

    [Theory]
    [InlineData(VatCategory.Exempt)]
    [InlineData(VatCategory.ReverseCharge)]
    [InlineData(VatCategory.ExportOutsideEu)]
    public void EinLeererSteuersatzWirdBeimWechselNull(VatCategory category)
        => Assert.Equal("0", new InvoiceLineDraft { VatCategory = category }.VatRate);

    [Fact]
    public void EinEingetragenerSteuersatzBleibtBeimWechselStehen()
    {
        var line = new InvoiceLineDraft { VatRate = "19" };

        line.VatCategory = VatCategory.Exempt;

        Assert.Equal("19", line.VatRate);
    }

    [Theory]
    [InlineData(VatCategory.StandardRate)]
    [InlineData(VatCategory.ZeroRated)]
    public void AndereKategorienFüllenDenSteuersatzNicht(VatCategory category)
    {
        var line = new InvoiceLineDraft { VatCategory = VatCategory.Exempt, VatRate = string.Empty };

        line.VatCategory = category;

        Assert.Empty(line.VatRate);
    }

    /// <summary>Die Befundmeldung nennt das Feld so, wie es im Formular heißt.</summary>
    [Fact]
    public void EineLeereBegründungHältDieRechnungAnUndNenntDasFeld()
    {
        ValidationFinding finding = Assert.Single(
            Validate(SelectableCategoryDrafts.For(VatCategory.Exempt, reason: "  ")).Findings,
            f => f.RuleId == "APP-VAT-012");

        Assert.Equal(FindingSeverity.Error, finding.Severity);
        Assert.Contains("Begründung für E – steuerbefreit", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void JedeAuswählbareKategorieErgibtAusDemFormularEineFehlerfreieRechnung()
    {
        foreach (VatCategory category in CodeValues.SelectableVatCategories)
        {
            ValidationReport report = Validate(SelectableCategoryDrafts.For(category));

            Assert.False(
                report.HasErrors,
                $"{category}: {string.Join(" | ", report.Findings.Select(f => f.Message))}");
        }
    }

    [Fact]
    public void AusfuhrOhneUstIdNrDesVerkäufersWirdAngehalten()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.ExportOutsideEu);
        Assert.DoesNotContain(Validate(draft).Findings, f => f.RuleId == "APP-VAT-016");

        draft.SellerVatId = string.Empty;

        ValidationFinding finding = Assert.Single(
            Validate(draft).Findings, f => f.RuleId == "APP-VAT-016");
        Assert.Equal(FindingSeverity.Error, finding.Severity);
        Assert.Equal("BR-G-02", finding.NormRule);
    }

    private static ValidationReport Validate(InvoiceDraft draft)
    {
        ValidationReport build = draft.TryBuildInvoice(out Invoice? invoice);
        Assert.False(build.HasErrors, string.Join(" | ", build.Findings.Select(f => f.Message)));
        Assert.NotNull(invoice);

        return new En16931RuleValidator().Validate(
            invoice, InvoiceCalculator.Calculate(invoice));
    }

    private static InvoiceDraft DraftWith(params VatCategory[] categories)
    {
        var draft = new InvoiceDraft();

        foreach (VatCategory category in categories)
        {
            draft.AddLine().VatCategory = category;
        }

        draft.UpdateExemptionReasons();

        return draft;
    }
}
