using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Models;

/// <summary>Anzahlungen im Formular (ER-050-PAY-01).</summary>
public sealed class PrepaymentDraftTests
{
    [Fact]
    public void SteuerUndBruttoWerdenAusgerechnet()
    {
        var item = new PrepaymentDraft { NetAmount = "400", VatRate = "19" };

        Assert.Equal("76,00", item.TaxAmount);
        Assert.Equal("476,00", item.GrossAmount);

        item.NetAmount = "100,50";
        Assert.Equal("19,10", item.TaxAmount);
        Assert.Equal("119,60", item.GrossAmount);

        item.VatRate = "7";
        Assert.Equal("7,04", item.TaxAmount);
    }

    [Fact]
    public void EineEingetrageneSteuerBleibtBisSieGeleertWird()
    {
        var item = new PrepaymentDraft { NetAmount = "400", VatRate = "19", TaxAmount = "76,01" };

        item.VatRate = "19,0";
        Assert.Equal("76,01", item.TaxAmount);
        Assert.Equal("476,01", item.GrossAmount);

        item.TaxAmount = string.Empty;
        Assert.Equal("76,00", item.TaxAmount);
    }

    [Theory]
    [InlineData("", "19")]
    [InlineData("400", "")]
    [InlineData("abc", "19")]
    public void OhneLesbareAngabenBleibtDieSteuerLeer(string net, string rate)
    {
        var item = new PrepaymentDraft { NetAmount = net, VatRate = rate };

        Assert.Empty(item.TaxAmount);
        Assert.Empty(item.GrossAmount);
    }

    [Fact]
    public void DerSatzWirdNurVorgeschlagenWennErEindeutigIst()
    {
        InvoiceDraft draft = InvoiceKindDraftTests.Draft(InvoiceKind.Invoice);
        Assert.Equal("19", draft.AddPrepayment().VatRate);

        draft.AddLine().VatRate = "7";
        Assert.Empty(draft.AddPrepayment().VatRate);
        Assert.Empty(new InvoiceDraft().AddPrepayment().VatRate);
    }

    [Fact]
    public void DieBruttosummeWirdVomZahlbetragAbgezogen()
    {
        InvoiceDraft draft = InvoiceKindDraftTests.Draft(InvoiceKind.Invoice);
        PrepaymentDraft item = draft.AddPrepayment();
        item.NetAmount = "40";
        item.InvoiceNumber = " AR-1 ";
        item.Date = new DateOnly(2026, 11, 1);
        draft.AddPrepayment().NetAmount = "10";

        Invoice invoice = InvoiceKindDraftTests.Build(draft);

        Assert.Equal(59.50m, invoice.PaidAmount);
        Assert.Equal(
            [
                new Prepayment(40m, 19m, 7.60m, "AR-1", new DateOnly(2026, 11, 1)),
                new Prepayment(10m, 19m, 1.90m),
            ],
            invoice.Prepayments);
        Assert.Equal(59.50m, draft.TryCalculateTotals()!.DuePayableAmount);
    }

    [Theory]
    [InlineData("", "19", "APP-EDT-041")]
    [InlineData("viel", "19", "APP-EDT-041")]
    [InlineData("40", "", "APP-EDT-042")]
    public void EineUnvollständigeAnzahlungHältDieRechnungAuf(string net, string rate, string ruleId)
    {
        InvoiceDraft draft = InvoiceKindDraftTests.Draft(InvoiceKind.Invoice);
        PrepaymentDraft item = draft.AddPrepayment();
        item.NetAmount = net;
        item.VatRate = rate;

        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        Assert.Null(invoice);
        Assert.Contains(report.Findings, f => f.RuleId == ruleId);
        Assert.Null(draft.TryCalculateTotals());
        Assert.Empty(draft.PrepaymentText);
    }

    [Fact]
    public void DasZurücksetzenEntferntDieAnzahlungen()
    {
        var draft = new InvoiceDraft();
        draft.AddPrepayment();

        draft.Reset();

        Assert.Empty(draft.Prepayments);
    }

    [Fact]
    public void DerTextNenntJedeZeileUndDieSumme()
    {
        InvoiceDraft draft = InvoiceKindDraftTests.Draft(InvoiceKind.Invoice);
        PrepaymentDraft first = draft.AddPrepayment();
        first.NetAmount = "1000";
        first.InvoiceNumber = "AR-1";
        first.Date = new DateOnly(2026, 11, 1);
        PrepaymentDraft second = draft.AddPrepayment();
        second.NetAmount = "100";
        second.VatRate = "7";

        const string Expected =
            "Abzüglich erhaltener Anzahlungen:\n"
            + "Rechnung AR-1 vom 01.11.2026: netto 1.000,00 EUR, 19 % USt. 190,00 EUR, brutto 1.190,00 EUR\n"
            + "Anzahlung: netto 100,00 EUR, 7 % USt. 7,00 EUR, brutto 107,00 EUR\n"
            + "Summe: netto 1.100,00 EUR, USt. 197,00 EUR, brutto 1.297,00 EUR";

        Assert.Equal(Expected, draft.PrepaymentText);
        Assert.Equal([Expected], InvoiceWording.Notes(InvoiceKindDraftTests.Build(draft)));
    }

    [Fact]
    public void OhneAnzahlungGibtEsKeinenText()
    {
        Assert.Null(InvoiceWording.PrepaymentText([], "EUR"));
        Assert.Empty(new InvoiceDraft().PrepaymentText);
    }
}
