using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Slice 6 – die Positionstabelle zeigt die Beschreibung.
///
/// **Warum das nötig ist:** Die Erkennung liest Fortsetzungszeilen einer
/// Position als Beschreibung (BT-154), und der Schreiber trägt sie in die
/// CII-Datei ein. Ohne Spalte stünde damit ein Wert in der E-Rechnung, den
/// der Anwender im Formular nie zu sehen bekommt und deshalb auch nicht
/// bestätigen kann. Genau das darf diese Anwendung nicht: Jeder Wert, der in
/// die Rechnung geht, muss vorher sichtbar und änderbar gewesen sein.
///
/// **Warum nur eine Spalte:** Kein Positionseditor, kein eigener Dialog, kein
/// Umbau der Tabelle. Die Beschreibung ist ein Textfeld wie die Bezeichnung
/// auch.
/// </summary>
public sealed class PositionColumnTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void DieBeschreibungHatEineEigeneSpalte()
    {
        XElement spalte = Column("Beschreibung");

        Assert.Equal(
            "{Binding Description}",
            spalte.Attribute("Binding")?.Value);
    }

    /// <summary>
    /// Anzeigen genügt nicht. Ein Wert, der in die E-Rechnung geht, muss
    /// änderbar sein – sonst ist die Bestätigung durch den Menschen nur
    /// Ansicht.
    /// </summary>
    [Fact]
    public void DieBeschreibungIstBearbeitbar()
        => Assert.NotEqual(
            "True",
            Column("Beschreibung").Attribute("IsReadOnly")?.Value ?? "False");

    /// <summary>
    /// Die Spalten und ihre Reihenfolge stehen fest. Der Rabatt folgt auf den
    /// Einzelpreis, wie in den meisten Rechnungen (ER-034-LIN-01).
    /// </summary>
    [Fact]
    public void DieBestehendenSpaltenBleibenUnberührt()
    {
        string[] überschriften =
        [
            .. Grid().Descendants()
                .Where(e => e.Name.LocalName.StartsWith("DataGrid", StringComparison.Ordinal)
                            && e.Attribute("Header") is not null)
                .Select(e => e.Attribute("Header")!.Value),
        ];

        Assert.Equal(
            [
                "Nr.", "Bezeichnung", "Beschreibung", "Menge", "Einheit",
                "Einzelpreis", "Rabatt €", "Steuersatz %", "Steuerkategorie",
            ],
            überschriften);
    }

    /// <summary>
    /// ER-034-UI-01: Beide Angaben gehen in die E-Rechnung und müssen im
    /// Formular zu sehen und zu ändern sein.
    /// </summary>
    [Theory]
    [InlineData("Bestellnummer", "OrderReference")]
    // Die Beschriftung der Kundenreferenz richtet sich nach dem Format
    // (ER-040-FLD-01); beide Wortlaute prüft XRechnungFieldTests.
    [InlineData("{Binding BuyerReferenceLabel}", "BuyerReference")]
    public void BestellnummerUndKundenreferenzStehenImFormular(string name, string property)
    {
        XElement field = Assert.Single(
            View().Descendants(Presentation + "TextBox"),
            e => e.Attribute("AutomationProperties.Name")?.Value.StartsWith(name, StringComparison.Ordinal) == true);

        Assert.Equal(
            $"{{Binding Draft.{property}, UpdateSourceTrigger=PropertyChanged}}",
            field.Attribute("Text")?.Value);
    }

    private static XElement Column(string header)
        => Assert.Single(
            Grid().Descendants(),
            e => e.Attribute("Header")?.Value == header);

    private static XElement Grid()
        => Assert.Single(
            View().Descendants(Presentation + "DataGrid"),
            g => g.Attribute(XNamespace.Get(
                "http://schemas.microsoft.com/winfx/2006/xaml") + "Name")?.Value == "Positionen");

    private static XDocument View()
        => XDocument.Load(ProjectFiles
            .With(".xaml")
            .Single(p => Path.GetFileName(p) == "InvoiceDataView.xaml"));
}
