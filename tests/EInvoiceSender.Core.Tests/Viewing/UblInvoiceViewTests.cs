using System.Text;
using EInvoiceSender.Core.Viewing;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.Core.Tests.Viewing;

/// <summary>
/// ER-070-LES-02: Dieselbe Rechnung in CII und in UBL ergibt dieselbe Anzeige.
/// </summary>
public sealed class UblInvoiceViewTests
{
    private const string InvoiceFile = "alle-angaben-ubl.xml";
    private const string CreditNoteFile = "alle-angaben-ubl-gutschrift.xml";

    /// <summary>
    /// Verglichen wird mit derselben Sollfassung wie bei CII. Was beide Sprachen
    /// von Haus aus unterscheidet, steht hier einzeln und nirgends sonst.
    /// </summary>
    [Fact]
    public void DieselbeRechnungErgibtInUblDieselbeAnzeige()
        => Assert.Equal(ExpectedForUbl(), Page(InvoiceFile));

    /// <summary>In einer Gutschrift heißen Art, Positionen und Mengen anders, und die Fälligkeit steht woanders.</summary>
    [Fact]
    public void EineGutschriftErgibtDieselbeAnzeige()
        => Assert.Equal(
            Replace(ExpectedForUbl(), "380 – Handelsrechnung", "381 – Gutschrift"),
            Page(CreditNoteFile));

    [Theory]
    [InlineData(InvoiceFile)]
    [InlineData(CreditNoteFile)]
    public void KeinWertDerDateiVerschwindetUnbemerkt(string file)
        => InvoicePageTests.AssertEveryValueMatters(PageText.Fixture(file));

    [Theory]
    [InlineData("#AAK#Text", "Bemerkung (AAK)", "Text")]
    [InlineData("Text #AAK# mittendrin", "Bemerkung", "Text #AAK# mittendrin")]
    [InlineData("#AAK#", "Bemerkung", "#AAK#")]
    [InlineData("#1#Rabatt", "Bemerkung", "#1#Rabatt")]
    [InlineData("#AAK#Zeile 1\nZeile 2", "Bemerkung (AAK)", "Zeile 1\nZeile 2")]
    public void DasKennzeichenEinerBemerkungWirdAbgetrennt(string note, string label, string text)
    {
        InvoicePage page = PageText.Read(Minimal($"<cbc:ID>NR-1</cbc:ID><cbc:Note>{note}</cbc:Note>"));

        Assert.Equal(
            [$"{label}: {text}"],
            page.ClosingSections.Single(section => section.Title == "Bemerkungen").Entries.Select(entry => entry.ToString()));
    }

    /// <summary>Unterpositionen gehören zur Erweiterung der XRechnung und nicht zur Norm. Sie werden genannt.</summary>
    [Fact]
    public void UnterpositionenWerdenMitStelleGenannt()
    {
        InvoicePage page = PageText.Read(Minimal(
            "<cbc:ID>NR-1</cbc:ID><cac:InvoiceLine><cbc:ID>1</cbc:ID><cac:SubInvoiceLine><cbc:ID>1.1</cbc:ID>"
            + "</cac:SubInvoiceLine></cac:InvoiceLine>"));

        Assert.Single(page.Lines);
        Assert.Equal(["InvoiceLine/SubInvoiceLine/ID: 1.1"], page.NotShown.Select(entry => entry.ToString()));
    }

    [Fact]
    public void DieKerndatenStammenAusDerselbenDatei()
    {
        CiiInspection inspection = Inspect(PageText.Fixture(InvoiceFile));
        CiiInvoiceSummary ubl = Assert.IsType<CiiInvoiceSummary>(inspection.Summary);
        CiiInvoiceSummary cii = Assert.IsType<CiiInvoiceSummary>(Inspect(PageText.Fixture("alle-angaben.xml")).Summary);

        Assert.Equal(CiiStructureStatus.Ubl, inspection.Status);
        Assert.Equal(cii.PrecedingInvoiceNumbers, ubl.PrecedingInvoiceNumbers);
        Assert.Equal(cii with { PrecedingInvoiceNumbers = [] }, ubl with { PrecedingInvoiceNumbers = [] });
    }

    /// <summary>Eine Wurzel allein ist noch keine Rechnung, und ein fremder Namensraum erst recht nicht.</summary>
    [Theory]
    [InlineData("<Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\"/>")]
    [InlineData("<Order xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Order-2\"/>")]
    [InlineData("<CreditNote xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\"/>")]
    public void AnderesUblWirdNichtAlsRechnungGelesen(string xml)
        => Assert.Equal(CiiStructureStatus.NotCii, Inspect(xml).Status);

    /// <summary>
    /// Die Gegenprüfung erzeugter Dateien liest weiter nur CII. Eine UBL-Datei
    /// darf dort nie als eigene Ausgabe durchgehen.
    /// </summary>
    [Fact]
    public void DieGegenprüfungDerErzeugungLiestKeinUbl()
        => Assert.Null(new CiiInvoiceReader().ReadEcho(Encoding.UTF8.GetBytes(PageText.Fixture(InvoiceFile))));

    private static string Page(string file) => PageText.Write(PageText.Read(PageText.Fixture(file)));

    private static CiiInspection Inspect(string xml) => new CiiInvoiceReader().Inspect(Encoding.UTF8.GetBytes(xml));

    private static string ExpectedForUbl()
    {
        string text = PageText.Fixture("alle-angaben.txt").ReplaceLineEndings("\n");

        // UBL hat eigene Zahlen für das Steuerdatum.
        text = Replace(text, "5 – Rechnungsdatum", "3 – Rechnungsdatum");
        // Ein Projekt hat dort keinen Namen, der Bruttopreis keine eigene Menge.
        text = Replace(text, " / Projektname", "");
        text = Replace(text, " / vor Nachlass je 10 C62 – Stück", "");
        // UBL verlangt zur Karte ein Netz, das die Norm nicht kennt.
        return text + "PaymentMeans/CardAccount/NetworkID: Kartennetz\n";
    }

    private static string Replace(string text, string from, string to)
    {
        Assert.Contains(from, text, StringComparison.Ordinal);

        return text.Replace(from, to, StringComparison.Ordinal);
    }

    private static string Minimal(string content) => $"""
        <u:Invoice xmlns:u="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
            xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
            xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">{content}</u:Invoice>
        """;
}
