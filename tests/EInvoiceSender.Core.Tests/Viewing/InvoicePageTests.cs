using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Viewing;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.Core.Tests.Viewing;

/// <summary>
/// ER-070-LES-01: eine fremde E-Rechnung so zeigen, wie man sie kennt.
///
/// Die wichtigste Zusage ist, dass nichts verschwindet: Was in der Datei steht,
/// steht entweder an seinem Platz oder unter „Weitere Angaben“.
/// </summary>
public sealed partial class InvoicePageTests
{
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private static readonly string Everything = PageText.Fixture("alle-angaben.xml");

    /// <summary>
    /// Die Musterdatei enthält jede Angabe der Norm. Die Sollfassung daneben ist
    /// von Hand durchgesehen. Neu erzeugt wird sie wie die übrigen Sollfassungen
    /// mit <c>UPDATE_GOLDEN_MASTERS=1</c>, nur nach bewusster Änderung.
    /// </summary>
    [Fact]
    public void JedeAngabeDerNormHatIhrenPlatz()
    {
        string actual = PageText.Write(PageText.Read(Everything));

        if (Environment.GetEnvironmentVariable("UPDATE_GOLDEN_MASTERS") == "1")
        {
            File.WriteAllText(PageText.FixturePath("alle-angaben.txt"), actual);
        }

        Assert.Equal(PageText.Fixture("alle-angaben.txt").ReplaceLineEndings("\n"), actual);
    }

    [Fact]
    public void DieMusterdateiEnthältWirklichJedeNummerDerNorm()
    {
        ViewedInvoice invoice = new CiiInvoiceReader().Inspect(System.Text.Encoding.UTF8.GetBytes(Everything)).Invoice!;
        ViewedGroup[] groups =
        [
            invoice.Document, .. invoice.Notes, .. invoice.PrecedingInvoices, .. invoice.Payments,
            .. invoice.Taxes, .. invoice.Attachments, .. invoice.Charges, .. invoice.Lines.Select(line => line.Details),
        ];
        HashSet<string> read = [.. groups.SelectMany(group => group.Values).Select(value => value.Term)];

        // Rabatt und Zuschlag haben je Stelle eigene Nummern und werden unter
        // denen des Rabatts gelesen (99 bis 105 und 136 bis 145). 4 gibt es nicht,
        // 161 bis 165 folgen auf 160.
        IEnumerable<string> missing = Enumerable.Range(1, 165)
            .Where(number => number is not 4 and not (>= 99 and <= 105) and not (>= 136 and <= 145))
            .Select(number => $"BT-{number}")
            .Where(term => !read.Contains(term));

        Assert.Empty(missing);
        Assert.Equal(["true", "false"], invoice.Lines[0].Charges.Select(c => c.First("CHARGE")).Reverse());
    }

    /// <summary>
    /// Jeder einzelne Wert der Datei wird verändert, und jedes Mal muss sich die
    /// Seite ändern. Bliebe sie gleich, ginge diese Angabe stillschweigend verloren.
    /// </summary>
    [Fact]
    public void KeinWertDerDateiVerschwindetUnbemerkt() => AssertEveryValueMatters(Everything);

    internal static void AssertEveryValueMatters(string xml)
    {
        string before = PageText.Write(PageText.Read(xml));
        XDocument document = XDocument.Parse(xml);
        List<string> silent = [];
        int count = 0;

        foreach (XElement element in document.Descendants().ToList())
        {
            if (!element.HasElements)
            {
                string value = element.Value;
                element.Value = value + "9";
                Compare(element.Name.LocalName);
                element.Value = value;
            }

            foreach (XAttribute attribute in element.Attributes().Where(a => !a.IsNamespaceDeclaration).ToList())
            {
                string value = attribute.Value;
                attribute.Value = value + "9";
                Compare($"{element.Name.LocalName}/@{attribute.Name.LocalName}");
                attribute.Value = value;
            }
        }

        Assert.True(count > 200, $"Nur {count} Werte geprüft.");
        Assert.Empty(silent);

        void Compare(string name)
        {
            count++;
            if (PageText.Write(PageText.Read(document.ToString())) == before)
            {
                silent.Add(name);
            }
        }
    }

    // --------------------------------------------- eigene Rechnungen

    /// <summary>Verglichen wird mit den Ausgangsdaten der Rechnung, nicht mit der XML.</summary>
    [Theory]
    [MemberData(nameof(GoldenMasterTests.ScenarioKeys), MemberType = typeof(GoldenMasterTests))]
    public void EigeneRechnungenErscheinenMitIhrenAusgangsdaten(string key)
    {
        Invoice invoice = InvoiceScenarios.ByKey(key).Invoice;
        InvoiceTotals totals = InvoiceCalculator.Calculate(invoice);
        InvoicePage page = PageText.Read(new CiiInvoiceWriter().Write(invoice, totals));

        Assert.Empty(page.NotShown);
        Assert.Equal(invoice.InvoiceNumber, Entry(page, "Rechnung", "Rechnungsnummer"));
        Assert.Equal(invoice.IssueDate.ToString("dd.MM.yyyy", German), Entry(page, "Rechnung", "Rechnungsdatum"));
        Assert.Equal(invoice.Seller.Name, Entry(page, "Rechnungssteller", "Name"));
        Assert.Equal(invoice.Buyer.Name, Entry(page, "Empfänger", "Name"));
        Assert.Contains(invoice.Buyer.Address.City ?? "", Entry(page, "Empfänger", "Anschrift"), StringComparison.Ordinal);
        Assert.Equal(Money(totals.TaxBasisTotal), Entry(page, "Summen", "Netto"));
        Assert.Equal(Money(totals.GrandTotal), Entry(page, "Summen", "Brutto"));
        Assert.Equal(Money(totals.DuePayableAmount), Entry(page, "Summen", "Zu zahlen"));
        Assert.Equal(invoice.Lines.Select(line => line.Name), page.Lines.Select(line => line.Description.Split('\n')[0]));

        string Money(decimal amount) => $"{amount.ToString("N2", German)} {invoice.Currency.Value}";
    }

    // --------------------------------------------- fehlend, doppelt, unbekannt

    [Fact]
    public void FehlendeAngabenBekommenEinenStrich()
    {
        InvoicePage page = PageText.Read(Minimal("", ""));

        Assert.Equal("–", Entry(page, "Rechnung", "Rechnungsnummer"));
        Assert.Equal("–", Entry(page, "Rechnungssteller", "Anschrift"));
        Assert.Equal("–", Entry(page, "Summen", "Zu zahlen"));
        Assert.Equal("–", Entry(page, "Zahlung", "Fällig am"));

        // Seltenes erscheint nur, wenn es dasteht.
        Assert.DoesNotContain(page.Sections, section => section.Title is "Steuervertreter" or "Lieferung an");
        Assert.DoesNotContain(page.ClosingSections, section => section.Title is "Anlagen" or "Bemerkungen");
    }

    [Fact]
    public void DoppelteAngabenErscheinenBeide()
    {
        InvoicePage page = PageText.Read(Minimal("<ram:ID>NR-1</ram:ID><ram:ID>NR-2</ram:ID>", ""));

        Assert.Equal("NR-1\nNR-2", Entry(page, "Rechnung", "Rechnungsnummer"));
    }

    [Theory]
    [InlineData("<ram:TypeCode>999</ram:TypeCode>", "Art der Rechnung", "999")]
    [InlineData("<ram:TypeCode>abc</ram:TypeCode>", "Art der Rechnung", "abc")]
    [InlineData("<ram:IssueDateTime><udt:DateTimeString format=\"102\">20261399</udt:DateTimeString></ram:IssueDateTime>", "Rechnungsdatum", "20261399")]
    [InlineData("<ram:IssueDateTime><udt:DateTimeString format=\"610\">202603</udt:DateTimeString></ram:IssueDateTime>", "Rechnungsdatum", "202603")]
    public void UnbekanntesErscheintUnverändert(string xml, string label, string expected)
        => Assert.Equal(expected, Entry(PageText.Read(Minimal(xml, "")), "Rechnung", label));

    /// <summary>Gerundet wird nicht, und aus einem unlesbaren Betrag wird keine Null.</summary>
    [Theory]
    [InlineData("1234.5", "1.234,50 EUR")]
    [InlineData("1234.56789", "1.234,56789 EUR")]
    [InlineData("-3", "-3,00 EUR")]
    [InlineData("1.234,56", "1.234,56")]
    [InlineData("1e3", "1e3")]
    public void BeträgeWerdenWederGerundetNochGeraten(string raw, string expected)
    {
        string xml = "<ram:InvoiceCurrencyCode>EUR</ram:InvoiceCurrencyCode><ram:SpecifiedTradeSettlementHeaderMonetarySummation>"
                     + $"<ram:DuePayableAmount>{raw}</ram:DuePayableAmount></ram:SpecifiedTradeSettlementHeaderMonetarySummation>";

        Assert.Equal(expected, Entry(PageText.Read(Minimal("", xml)), "Summen", "Zu zahlen"));
    }

    /// <summary>
    /// Weicht die Währung eines Betrags ab, steht sie dabei. Sonst läse man
    /// Franken als Euro.
    /// </summary>
    [Fact]
    public void EinBetragInAndererWährungNenntSie()
    {
        InvoicePage page = PageText.Read(Minimal(
            "",
            "<ram:InvoiceCurrencyCode>EUR</ram:InvoiceCurrencyCode><ram:SpecifiedTradeSettlementHeaderMonetarySummation>"
            + "<ram:DuePayableAmount currencyID=\"CHF\">5</ram:DuePayableAmount></ram:SpecifiedTradeSettlementHeaderMonetarySummation>"));

        Assert.Equal("5,00 CHF", Entry(page, "Summen", "Zu zahlen"));
    }

    /// <summary>Angaben außerhalb der Norm, etwa aus EXTENDED, nennt die Seite mit ihrer Stelle.</summary>
    [Fact]
    public void AngabenOhnePlatzWerdenMitStelleGenannt()
    {
        InvoicePage page = PageText.Read(Minimal(
            "",
            "<ram:InvoicerTradeParty><ram:Name>Abrechnungsstelle</ram:Name></ram:InvoicerTradeParty>"
            + "<ram:SpecifiedLogisticsServiceCharge><ram:Description>Fracht</ram:Description></ram:SpecifiedLogisticsServiceCharge>"
            + "<ram:SpecifiedLogisticsServiceCharge><ram:Description>Maut</ram:Description></ram:SpecifiedLogisticsServiceCharge>"));

        Assert.Equal(
            [
                "SupplyChainTradeTransaction/ApplicableHeaderTradeSettlement/InvoicerTradeParty/Name: Abrechnungsstelle",
                "SupplyChainTradeTransaction/ApplicableHeaderTradeSettlement/SpecifiedLogisticsServiceCharge/Description: Fracht (insgesamt 2-mal)",
            ],
            page.NotShown.Select(entry => entry.ToString()));
    }

    [Fact]
    public void AuchEinFremdesAttributWirdGenannt()
    {
        InvoicePage page = PageText.Read(Minimal("<ram:ID schemeName=\"Intern\">NR-1</ram:ID>", ""));

        Assert.Equal(["ExchangedDocument/ID/@schemeName: Intern"], page.NotShown.Select(entry => entry.ToString()));
    }

    /// <summary>
    /// Wer eine Nummer im Leser ergänzt und auf der Seite vergisst, soll das
    /// sehen. Der Wert erscheint dann unter seiner Nummer.
    /// </summary>
    [Fact]
    public void GelesenesOhnePlatzAufDerSeiteWirdGenannt()
    {
        var page = new InvoicePage(new ViewedInvoice
        {
            Document = new ViewedGroup([new ViewedValue("BT-1", "NR-1"), new ViewedValue("BT-999", "Neu")]),
        });

        Assert.Equal(["BT-999: Neu"], page.NotShown.Select(entry => entry.ToString()));
    }

    [Fact]
    public void EineLangeListeOhnePlatzWirdBegrenztUndSagtEs()
    {
        string many = string.Concat(Enumerable.Range(1, 250).Select(n => $"<ram:Fremd{n}>x</ram:Fremd{n}>"));

        InvoicePage page = PageText.Read(Minimal("", many));

        Assert.Equal(201, page.NotShown.Count);
        Assert.Equal("Weitere: 50 Stellen", page.NotShown[^1].ToString());
    }

    // --------------------------------------------- Profile und Umfang

    [Theory]
    [InlineData("urn:factur-x.eu:1p0:minimum", "Das Profil MINIMUM enthält keine Positionen.")]
    [InlineData("urn:factur-x.eu:1p0:basicwl", "Das Profil BASIC WL enthält keine Positionen.")]
    [InlineData("urn:cen.eu:en16931:2017", "In der Datei stehen keine Positionen.")]
    public void OhnePositionenStehtDerGrundDa(string profile, string expected)
        => Assert.StartsWith(
            expected, PageText.Read(Minimal("", "", profile)).MissingLinesText, StringComparison.Ordinal);

    [Fact]
    public void TausendPositionenKommenAlleAn()
    {
        string line = LinePattern().Match(Everything).Value;
        string xml = LinePattern().Replace(
            Everything,
            string.Concat(Enumerable.Range(1, 1000).Select(number => line.Replace(
                "<ram:LineID>1</ram:LineID>", $"<ram:LineID>{number}</ram:LineID>", StringComparison.Ordinal))));

        InvoicePage page = PageText.Read(xml);

        Assert.Equal(1000, page.Lines.Count);
        Assert.Equal("1000", page.Lines[^1].Number);
        Assert.Empty(page.NotShown);
    }

    /// <summary>Die Größe kommt aus der Länge des Textes. Zeilenumbrüche darin zählen nicht mit.</summary>
    [Theory]
    [InlineData("SGFsbG8gV2VsdA==", "10 Bytes")]
    [InlineData("SGFs\n  bG8g\nV2VsdA==", "10 Bytes")]
    public void DieGrößeEinerAnlageStimmt(string content, string expected)
    {
        string xml = Everything.Replace("SGFsbG8gV2VsdA==", content, StringComparison.Ordinal);

        Assert.Contains(
            $"Größe {expected}\n",
            PageText.Read(xml).ClosingSections.Single(section => section.Title == "Anlagen").Entries[0].Text,
            StringComparison.Ordinal);
    }

    [GeneratedRegex("<ram:IncludedSupplyChainTradeLineItem>.*</ram:IncludedSupplyChainTradeLineItem>", RegexOptions.Singleline)]
    private static partial Regex LinePattern();

    private static string Entry(InvoicePage page, string section, string label)
        => page.Sections.Concat(page.ClosingSections).Single(item => item.Title == section)
            .Entries.Single(entry => entry.Label == label).Text;

    private static string Minimal(string document, string settlement, string profile = "urn:cen.eu:en16931:2017") => $"""
        <rsm:CrossIndustryInvoice xmlns:rsm="{CiiConstants.NsRsm}" xmlns:ram="{CiiConstants.NsRam}" xmlns:udt="{CiiConstants.NsUdt}">
          <rsm:ExchangedDocumentContext><ram:GuidelineSpecifiedDocumentContextParameter><ram:ID>{profile}</ram:ID></ram:GuidelineSpecifiedDocumentContextParameter></rsm:ExchangedDocumentContext>
          <rsm:ExchangedDocument>{document}</rsm:ExchangedDocument>
          <rsm:SupplyChainTradeTransaction>
            <ram:ApplicableHeaderTradeAgreement />
            <ram:ApplicableHeaderTradeDelivery />
            <ram:ApplicableHeaderTradeSettlement>{settlement}</ram:ApplicableHeaderTradeSettlement>
          </rsm:SupplyChainTradeTransaction>
        </rsm:CrossIndustryInvoice>
        """;
}
