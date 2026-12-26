using System.Text;
using System.Xml.Linq;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Tests.Models;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.Core.Tests.Zugferd;

/// <summary>Verweis auf die ursprüngliche Rechnung in der XML (ER-050-TYP-01).</summary>
public sealed class PrecedingInvoiceTests
{
    private static readonly XNamespace Ram = CiiConstants.NsRam;

    [Fact]
    public void DerVerweisStehtHinterDenSummenUndWirdZurückgelesen()
    {
        byte[] xml = Write(InvoiceWordingTests.Create(InvoiceKind.Cancellation, -1));
        XElement reference = Assert.Single(Parse(xml).Descendants(Ram + "InvoiceReferencedDocument"));

        Assert.Equal(
            "SpecifiedTradeSettlementHeaderMonetarySummation",
            ((XElement)reference.PreviousNode!).Name.LocalName);
        Assert.Equal("RE-1", reference.Element(Ram + "IssuerAssignedID")!.Value);

        XElement date = Assert.Single(reference.Element(Ram + "FormattedIssueDateTime")!.Elements());
        Assert.Equal(XName.Get("DateTimeString", CiiConstants.NsQdt), date.Name);
        Assert.Equal("102", date.Attribute("format")!.Value);
        Assert.Equal("20261201", date.Value);

        InvoiceEcho echo = new CiiInvoiceReader().ReadEcho(xml)!;
        Assert.Equal("384", echo.TypeCode);
        Assert.Equal(["RE-1"], echo.PrecedingInvoiceNumbers);
        Assert.Equal(new DateOnly(2026, 12, 1), echo.PrecedingInvoiceDate);
        Assert.Equal(-119m, echo.DuePayableAmount);
        Assert.Equal(0m, echo.PaidAmount);
    }

    [Fact]
    public void OhneDatumStehtNurDieNummer()
    {
        byte[] xml = Write(InvoiceWordingTests.Create(InvoiceKind.CreditNote, 1) with
        {
            PrecedingInvoice = new InvoiceReference("RE-1"),
        });

        Assert.Empty(Parse(xml).Descendants(Ram + "FormattedIssueDateTime"));
        Assert.Null(new CiiInvoiceReader().ReadEcho(xml)!.PrecedingInvoiceDate);
    }

    [Fact]
    public void JederFreitextWirdEinzelnGeschrieben()
    {
        byte[] xml = Write(InvoiceWordingTests.Create(InvoiceKind.Replacement, 1) with { Note = "Danke." });

        Assert.Equal(
            ["Danke.", "Ersetzt Rechnung RE-1 vom 01.12.2026"],
            Parse(xml).Descendants(Ram + "IncludedNote").Select(n => n.Element(Ram + "Content")!.Value));
    }

    [Fact]
    public void EineGewöhnlicheRechnungHatKeinenVerweis()
    {
        byte[] xml = Write(InvoiceWordingTests.Create(InvoiceKind.Invoice, 1));

        Assert.Empty(Parse(xml).Descendants(Ram + "InvoiceReferencedDocument"));
        Assert.Empty(new CiiInvoiceReader().ReadEcho(xml)!.PrecedingInvoiceNumbers);
    }

    private static byte[] Write(Invoice invoice)
        => new CiiInvoiceWriter().Write(invoice, InvoiceCalculator.Calculate(invoice));

    private static XDocument Parse(byte[] xml)
        => XDocument.Parse(Encoding.UTF8.GetString(xml).TrimStart('\uFEFF'));
}
