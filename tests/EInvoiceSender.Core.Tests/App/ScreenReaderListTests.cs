using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Viewing;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-060-FIX-02 – was ein Vorleseprogramm von den Auswahlfeldern und Listen
/// aus 0.6.0 erfährt. Gefunden bei der Abnahme am Windows-Rechner; hier wird
/// der Quelltext geprüft.
/// </summary>
public sealed class ScreenReaderListTests
{
    /// <summary>
    /// WPF nennt einen Eintrag so, wie er sich als Text ausgibt. Ohne eigenen
    /// Text wären das Typname und alle Felder.
    /// </summary>
    [Theory]
    [InlineData("HeadingRowChoice", "Text;")]
    [InlineData("ColumnRoleChoice", "Text;")]
    [InlineData("HeadingViewModel", "Text;")]
    [InlineData("BatchRow", "$\"{Name}, {StateText}\";")]
    [InlineData("TableLayoutRow", "Headings;")]
    [InlineData("RememberedBuyerRow", "$\"{Buyer.Name}, {Place}\";")]
    [InlineData("FindingViewModel", "$\"{SeverityLabel}: {Message}\";")]
    [InlineData("DetectionNote", "$\"{KindLabel}: {Text}\";")]
    [InlineData("StepProgressViewModel", "$\"{StateLabel}: {Description}\";")]
    public void EinträgeGebenSichMitIhremSichtbarenTextAus(string type, string text)
        => Assert.Contains(
            "public override string ToString() => " + text, Declaration(type), StringComparison.Ordinal);

    /// <summary>
    /// WPF merkt sich den Eintrag für Vorleseprogramme je gleichem Wert. Wird
    /// die Liste neu gefüllt, hinge ein gleich gebliebener Record an der alten
    /// Zeile: Ihr Knopf wäre zu sehen, aber nicht mehr zu erreichen.
    /// </summary>
    [Theory]
    [InlineData("BatchRow")]
    [InlineData("TableLayoutRow")]
    [InlineData("RememberedBuyerRow")]
    [InlineData("DetectionNote")]
    public void ZeilenNeuGefüllterListenGleichenNurSichSelbst(string type)
        => Assert.StartsWith("sealed class " + type + "(", Declaration(type), StringComparison.Ordinal);

    [Fact]
    public void GelesenePositionGibtSichMitNummerUndNameAus()
        => Assert.Equal(
            "2. Papier",
            new TablePosition(2, "Papier", "3", "Stück", "10,00", string.Empty, "19 %", "30,00").ToString());

    /// <summary>ER-070-FIX-02: die Seite „E-Rechnung ansehen“ und die Dateien im Anhang.</summary>
    [Fact]
    public void AngabenEinerRechnungGebenSichLesbarAus()
    {
        var entry = new PageEntry("Rechnungsnummer", "RE-1");

        Assert.Equal("Rechnungsnummer: RE-1", entry.ToString());
        Assert.Equal("Rechnung", new PageSection("Rechnung", [entry]).ToString());
        Assert.Equal(
            "1. Papier",
            new PageLine("1", "Papier\nArtikelnummer: 7", "3", "10,00 EUR", "19 %", "30,00 EUR").ToString());
        Assert.Equal("factur-x.xml", new EmbeddedFileInfo("factur-x.xml", "Alternative", "text/xml", 7).ToString());
    }

    /// <summary>Dieselbe Angabe in der nächsten Datei ist eine neue Zeile, sonst hinge sie an der alten.</summary>
    [Fact]
    public void GleicheAngabenZweierRechnungenSindVerschiedeneZeilen()
    {
        Assert.NotEqual(new PageEntry("Währung", "EUR"), new PageEntry("Währung", "EUR"));
        Assert.NotEqual(new PageLine("1", "", "", "", "", ""), new PageLine("1", "", "", "", "", ""));
    }

    /// <summary>ER-072-SR-01: Der Name folgt dem, was der Anwender gerade eingetragen hat.</summary>
    [Fact]
    public void PositionGibtSichMitNummerUndBezeichnungAus()
    {
        var line = new InvoiceLineDraft { Number = 2, Name = "Papier" };
        Assert.Equal("2. Papier", line.ToString());

        line.Name = "Pappe";
        Assert.Equal("2. Pappe", line.ToString());

        line.Name = string.Empty;
        Assert.Equal("2.", line.ToString());
    }

    [Theory]
    [InlineData(false, "", "Rabatt")]
    [InlineData(false, "Rabatt", "Rabatt")]
    [InlineData(false, "Treue", "Rabatt: Treue")]
    [InlineData(true, "Versand", "Zuschlag: Versand")]
    public void RabattUndZuschlagGebenSichMitArtUndGrundAus(bool isCharge, string reason, string expected)
        => Assert.Equal(expected, new AllowanceChargeDraft { IsCharge = isCharge, Reason = reason }.ToString());

    [Theory]
    [InlineData("", "Anzahlung")]
    [InlineData("AR-7", "Anzahlung AR-7")]
    public void AnzahlungGibtSichMitIhrerNummerAus(string number, string expected)
        => Assert.Equal(expected, new PrepaymentDraft { InvoiceNumber = number }.ToString());

    [Fact]
    public void BegründungGibtSichMitIhrerBeschriftungAus()
    {
        var reason = new ExemptionReasonDraft { Category = VatCategory.ReverseCharge };

        Assert.Equal(reason.Label, reason.ToString());
    }

    /// <summary>Die Deklaration ab „sealed“ bis zum Ende des Typs.</summary>
    private static string Declaration(string type)
    {
        string source = ProjectFiles.With(".cs")
            .Where(path => path.Contains("EInvoiceSender.App", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .Single(text => Start(text, type) >= 0);
        string body = source[Start(source, type)..];
        int end = body.IndexOf("\n}", StringComparison.Ordinal);

        return end < 0 ? body : body[..end];
    }

    private static int Start(string source, string type)
    {
        string[] kinds = ["sealed record ", "sealed class ", "sealed partial class "];

        return kinds
            .SelectMany(kind => new[] { kind + type + "(", kind + type + " :" })
            .Max(start => source.IndexOf(start, StringComparison.Ordinal));
    }
}
