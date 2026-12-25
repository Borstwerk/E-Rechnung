using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Tests.TestData;
using Xunit;

namespace EInvoiceSender.Core.Tests.Models;

/// <summary>Die Sätze zu Art, Verweis und Zahlrichtung (ER-050-TYP-01).</summary>
public sealed class InvoiceWordingTests
{
    [Theory]
    [InlineData(InvoiceKind.Invoice, 1, "Der Kunde zahlt 119,00 EUR.")]
    [InlineData(InvoiceKind.Cancellation, -1, "Der Kunde bekommt 119,00 EUR zurück.")]
    [InlineData(InvoiceKind.Cancellation, 1, "Der Kunde zahlt 119,00 EUR.")]
    [InlineData(InvoiceKind.CreditNote, 1, "Der Kunde bekommt 119,00 EUR zurück.")]
    [InlineData(InvoiceKind.Replacement, 1, "Ersetzt Rechnung RE-1. Der Kunde zahlt 119,00 EUR.")]
    public void DerSatzNenntWerZahlt(InvoiceKind kind, int quantity, string expected)
    {
        Invoice invoice = Create(kind, quantity);

        Assert.Equal(expected, InvoiceWording.PaymentDirection(invoice, InvoiceCalculator.Calculate(invoice)));
    }

    [Fact]
    public void EineVollBezahlteRechnungFordertNichts()
    {
        Invoice invoice = Create(InvoiceKind.Invoice, 1) with { PaidAmount = 119m };

        Assert.Equal(
            "Es ist nichts mehr zu zahlen.",
            InvoiceWording.PaymentDirection(invoice, InvoiceCalculator.Calculate(invoice)));
    }

    [Theory]
    [InlineData(InvoiceKind.Cancellation, "Korrektur zu Rechnung RE-1 vom 01.12.2026")]
    [InlineData(InvoiceKind.Replacement, "Ersetzt Rechnung RE-1 vom 01.12.2026")]
    [InlineData(InvoiceKind.CreditNote, "Gutschrift zu Rechnung RE-1 vom 01.12.2026")]
    public void DerVerweisStehtAlsSatzInDenFreitexten(InvoiceKind kind, string expected)
    {
        Invoice invoice = Create(kind, 1) with { Note = "Danke." };

        Assert.Equal(["Danke.", expected], InvoiceWording.Notes(invoice));
    }

    [Fact]
    public void OhneDatumNenntDerVerweisNurDieNummer()
        => Assert.Equal(
            "Korrektur zu Rechnung RE-1",
            InvoiceWording.ReferenceText(
                Create(InvoiceKind.Cancellation, -1) with { PrecedingInvoice = new InvoiceReference("RE-1") }));

    [Fact]
    public void EineGewöhnlicheRechnungHatKeinenZusätzlichenFreitext()
    {
        Assert.Empty(InvoiceWording.Notes(Create(InvoiceKind.Invoice, 1)));
        Assert.Null(InvoiceWording.ReferenceText(Create(InvoiceKind.Invoice, 1)));
    }

    [Theory]
    [InlineData(InvoiceKind.Invoice, "Rechnung RE-2026-0001", "die Rechnung RE-2026-0001")]
    [InlineData(InvoiceKind.Cancellation, "Rechnungskorrektur RE-2026-0001", "die Rechnungskorrektur RE-2026-0001")]
    [InlineData(InvoiceKind.Replacement, "Korrigierte Rechnung RE-2026-0001", "die korrigierte Rechnung RE-2026-0001")]
    [InlineData(InvoiceKind.CreditNote, "Gutschrift RE-2026-0001", "die Gutschrift RE-2026-0001")]
    public void DerMailEntwurfNenntDieArt(InvoiceKind kind, string subject, string mailObject)
    {
        Invoice invoice = Create(kind, 1);

        Assert.Equal(subject, InvoiceWording.MailSubject(invoice));
        Assert.Equal(mailObject, InvoiceWording.MailObject(invoice));
    }

    /// <summary>Jede Art hat einen eigenen Namen in der Auswahl.</summary>
    [Fact]
    public void DieAnzeigetexteSindVerschieden()
    {
        InvoiceKind[] kinds = Enum.GetValues<InvoiceKind>();

        Assert.Equal(kinds.Length, kinds.Select(k => k.ToDisplayText()).Distinct().Count());
        Assert.Equal(kinds.Length, kinds.Select(k => k.ToDocumentName()).Distinct().Count());
    }

    internal static Invoice Create(InvoiceKind kind, decimal quantity)
        => TestInvoices.Create([TestInvoices.Line(1, quantity, 100m)], typeCode: kind.ToTypeCode()) with
        {
            ReplacesPrecedingInvoice = kind == InvoiceKind.Replacement,
            PrecedingInvoice = kind == InvoiceKind.Invoice
                ? null
                : new InvoiceReference("RE-1", new DateOnly(2026, 12, 1)),
        };
}
