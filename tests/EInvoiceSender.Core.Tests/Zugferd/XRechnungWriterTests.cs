using System.Text;
using System.Xml.Linq;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.Core.Tests.Zugferd;

/// <summary>
/// Der Schreiber mit dem Format XRechnung (ER-040-XML-01). Dass ZUGFeRD
/// bytegleich bleibt, sichern die Golden Masters.
/// </summary>
public sealed class XRechnungWriterTests
{
    private const string XRechnungId = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0";

    private static readonly XNamespace Ram = CiiConstants.NsRam;

    [Fact]
    public void DieDateiTrägtKennungUndGeschäftsprozessInDieserReihenfolge()
    {
        var writer = new CiiInvoiceWriter(EInvoiceFormat.XRechnung);
        XDocument document = Load(writer);

        XElement[] context =
        [
            .. document.Root!.Element(XName.Get("ExchangedDocumentContext", CiiConstants.NsRsm))!.Elements(),
        ];

        Assert.Equal(
            ["BusinessProcessSpecifiedDocumentContextParameter", "GuidelineSpecifiedDocumentContextParameter"],
            context.Select(element => element.Name.LocalName));
        Assert.Equal("urn:fdc:peppol.eu:2017:poacc:billing:01:1.0", context[0].Element(Ram + "ID")!.Value);
        Assert.Equal(XRechnungId, context[1].Element(Ram + "ID")!.Value);
        Assert.Equal(XRechnungId, writer.ProfileId);
    }

    /// <summary>Berechnung und Inhalt sind dieselben, nur der Kopf unterscheidet sich.</summary>
    [Fact]
    public void AußerDemKopfStimmtDieDateiMitZugferdÜberein()
    {
        XDocument xrechnung = Load(new CiiInvoiceWriter(EInvoiceFormat.XRechnung));
        XDocument zugferd = Load(new CiiInvoiceWriter());

        foreach (XDocument document in new[] { xrechnung, zugferd })
        {
            document.Root!.Element(XName.Get("ExchangedDocumentContext", CiiConstants.NsRsm))!.Remove();
        }

        Assert.Equal(zugferd.ToString(), xrechnung.ToString());
    }

    /// <summary>
    /// Der Einzelpreis steht so genau in der Datei, wie er erfasst und verrechnet
    /// wurde. Auf zwei Stellen gekürzt ergäben Menge und Preis nicht mehr den
    /// Zeilenbetrag (PEPPOL-EN16931-R120).
    /// </summary>
    [Theory]
    [InlineData(EInvoiceFormat.Zugferd)]
    [InlineData(EInvoiceFormat.XRechnung)]
    public void DerEinzelpreisBehältSeineNachkommastellen(EInvoiceFormat format)
    {
        Invoice invoice = InvoiceScenarios.ByKey("06-rundung").Invoice;
        using var stream = new MemoryStream(
            new CiiInvoiceWriter(format).Write(invoice, InvoiceCalculator.Calculate(invoice)));

        Assert.Equal(
            ["0.335", "1.115", "2.225"],
            XDocument.Load(stream).Descendants(Ram + "ChargeAmount").Select(element => element.Value));
        Assert.Equal("95.00", Amounts.PriceToXmlString(95m));
        Assert.Equal("0.1235", Amounts.PriceToXmlString(0.12345m));
    }

    [Fact]
    public void OhneAngabeEntstehtWeiterhinZugferd()
    {
        var writer = new CiiInvoiceWriter();

        Assert.Equal(EInvoiceFormat.Zugferd, writer.Format);
        Assert.Equal(CiiConstants.ProfileEn16931, writer.ProfileId);
        Assert.DoesNotContain("BusinessProcess", Encoding.UTF8.GetString(Write(writer)), StringComparison.Ordinal);
    }

    [Fact]
    public void DieBezeichnungSagtNichtsÜberEinePdf()
    {
        string description = new CiiInvoiceWriter(EInvoiceFormat.XRechnung).FormatDescription;

        Assert.StartsWith("XRechnung 3.0", description, StringComparison.Ordinal);
        Assert.DoesNotContain("PDF", description, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("XRECHNUNG 3.0", CiiConstants.DescribeProfile(XRechnungId));
    }

    /// <summary>Kennung und Version stehen an genau einer Stelle.</summary>
    [Fact]
    public void DieVersionStehtNurInDenKonstanten()
    {
        string[] places =
        [
            .. ProjectFiles.With(".cs")
                .Where(path => path.Replace('\\', '/').Contains("/src/", StringComparison.Ordinal))
                .Where(path => File.ReadAllText(path).Contains("kosit:xrechnung_", StringComparison.Ordinal))
                .Select(path => Path.GetFileName(path)!),
        ];

        Assert.Equal(["CiiConstants.cs"], places);
    }

    [Fact]
    public void DerLeserLiestDieXRechnungVollständigZurück()
    {
        var writer = new CiiInvoiceWriter(EInvoiceFormat.XRechnung);
        Invoice invoice = Example();
        InvoiceTotals totals = InvoiceCalculator.Calculate(invoice);

        InvoiceEcho? echo = new CiiInvoiceReader().ReadEcho(writer.Write(invoice, totals));

        Assert.NotNull(echo);
        Assert.Equal(XRechnungId, echo.ProfileId);
        Assert.Equal(invoice.InvoiceNumber, echo.InvoiceNumber);
        Assert.Equal(totals.GrandTotal, echo.GrandTotal);
    }

    private static Invoice Example()
        => InvoiceScenarios.ByKey("05-rabatt").Invoice with { BuyerReference = "04011000-12345-03" };

    private static byte[] Write(CiiInvoiceWriter writer)
        => writer.Write(Example(), InvoiceCalculator.Calculate(Example()));

    private static XDocument Load(CiiInvoiceWriter writer)
    {
        using var stream = new MemoryStream(Write(writer));

        return XDocument.Load(stream);
    }
}
