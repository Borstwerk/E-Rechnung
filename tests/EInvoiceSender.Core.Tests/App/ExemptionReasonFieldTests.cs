using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Prüft, dass die Begründung der Steuerbefreiung in Schritt 2 einzugeben und
/// in Schritt 3 zu sehen ist (ER-032-TAX-01).
/// </summary>
public sealed class ExemptionReasonFieldTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void SchrittZweiHatEinBearbeitbaresFeldJeBegründung()
    {
        XElement list = Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "ItemsControl"),
            e => e.Attribute("ItemsSource")?.Value == "{Binding Draft.ExemptionReasons}");
        XElement input = Assert.Single(list.Descendants(Presentation + "ComboBox"));

        Assert.Equal("True", input.Attribute("IsEditable")?.Value);
        Assert.Equal("{Binding Suggestions}", input.Attribute("ItemsSource")?.Value);
        Assert.Equal(
            "{Binding Reason, UpdateSourceTrigger=PropertyChanged}", input.Attribute("Text")?.Value);
        Assert.Equal("{Binding Label}", input.Attribute("AutomationProperties.Name")?.Value);

        // Sonst ergänzt WPF beim Tippen den Vorschlag, und aus einem eigenen
        // Anfang „Steuer“ würde unbemerkt „Steuerbefreiung für Kleinunternehmer“.
        Assert.Equal("False", input.Attribute("IsTextSearchEnabled")?.Value);
    }

    [Fact]
    public void DerBereichErscheintNurBeiBedarf()
        => Assert.Contains(
            Load("InvoiceDataView.xaml").Descendants(),
            e => e.Attribute("Visibility")?.Value.Contains("HasExemptionReasons", StringComparison.Ordinal) == true);

    /// <summary>
    /// Die Auswahl stammt aus dem Kern. Eine eigene Liste in der Oberfläche
    /// könnte wieder Kategorien anbieten, die kein Test bis zum Ergebnis führt.
    /// </summary>
    [Fact]
    public void DieAuswahllisteStammtAusDemKern()
    {
        string source = Source("InvoiceDataViewModel.cs");

        Assert.Contains("CodeValues.SelectableVatCategories", source, StringComparison.Ordinal);
        Assert.DoesNotContain("new(VatCategory.", source, StringComparison.Ordinal);
    }

    [Fact]
    public void PositionsänderungenGleichenDieBegründungenAb()
        => Assert.Contains(
            "Draft.UpdateExemptionReasons();", Source("InvoiceDataViewModel.cs"), StringComparison.Ordinal);

    [Fact]
    public void SchrittDreiZeigtDieBegründung()
    {
        Assert.Contains(
            Load("ReviewView.xaml").Descendants(Presentation + "TextBlock"),
            e => e.Attribute("Text")?.Value == "{Binding ExemptionReasonText}");
        Assert.Contains(
            "OnPropertyChanged(nameof(ExemptionReasonText));",
            Source("ReviewViewModel.cs"),
            StringComparison.Ordinal);
    }

    private static XDocument Load(string fileName)
        => XDocument.Load(ProjectFiles.With(".xaml").Single(p => Path.GetFileName(p) == fileName));

    private static string Source(string fileName)
        => File.ReadAllText(ProjectFiles.With(".cs").Single(p => Path.GetFileName(p) == fileName));
}
