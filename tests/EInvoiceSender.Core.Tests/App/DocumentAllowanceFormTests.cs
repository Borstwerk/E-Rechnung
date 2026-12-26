using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Rabatt und Zuschläge auf die ganze Rechnung in Schritt 2 und 3
/// (ER-035-TOT-01). Was in die E-Rechnung geht, muss zu sehen und zu ändern
/// sein.
/// </summary>
public sealed class DocumentAllowanceFormTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void DieTabelleZeigtAlleAngabenBearbeitbar()
    {
        XElement[] columns =
        [
            .. Grid().Descendants().Where(e => e.Attribute("Header") is not null),
        ];

        Assert.Equal(
            ["Art", "Grund", "Betrag €", "Steuersatz %", "Steuerkategorie"],
            columns.Select(c => c.Attribute("Header")!.Value));
        Assert.Equal(
            ["{Binding IsCharge}", "{Binding Reason}", "{Binding Amount}", "{Binding VatRate}", "{Binding VatCategory}"],
            columns.Select(c => (c.Attribute("Binding") ?? c.Attribute("SelectedValueBinding"))!.Value));
        Assert.DoesNotContain(columns, c => c.Attribute("IsReadOnly")?.Value == "True");
    }

    /// <summary>
    /// Sonst stünde ein gerade getippter Betrag nur in der Zelle und fehlte in
    /// der Summe.
    /// </summary>
    [Theory]
    [InlineData("AddAllowanceCommand")]
    [InlineData("AddChargeCommand")]
    [InlineData("RemoveAllowanceChargeCommand")]
    public void JedeSchaltflächeSchließtDieBearbeitungAb(string command)
    {
        XElement button = Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "Button"),
            b => b.Attribute("Command")?.Value == $"{{Binding {command}}}");

        Assert.Equal("OnLineActionClicked", button.Attribute("Click")?.Value);
    }

    [Fact]
    public void BeideTabellenWerdenAbgeschlossen()
    {
        string source = Source("InvoiceDataView.xaml.cs");

        Assert.Contains("Positionen.CommitEdit(DataGridEditingUnit.Row", source, StringComparison.Ordinal);
        Assert.Contains("RabattUndVersand.CommitEdit(DataGridEditingUnit.Row", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ÄnderungenRechnenDieSummenNeu()
    {
        string source = Source("InvoiceDataViewModel.cs");

        Assert.Contains("Draft.AllowancesAndCharges.CollectionChanged +=", source, StringComparison.Ordinal);
        Assert.Contains("item.PropertyChanged +=", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("InvoiceDataView.xaml", "{Binding Totals.LineTotal, StringFormat=N2}")]
    [InlineData("InvoiceDataView.xaml", "{Binding Totals.AllowanceTotal, StringFormat=N2}")]
    [InlineData("InvoiceDataView.xaml", "{Binding Totals.ChargeTotal, StringFormat=N2}")]
    [InlineData("ReviewView.xaml", "{Binding AllowanceChargeText}")]
    public void DieSummenNennenRabattUndVersand(string view, string binding)
        => Assert.Contains(
            Load(view).Descendants(Presentation + "TextBlock"),
            e => e.Attribute("Text")?.Value == binding);

    [Fact]
    public void DieTabelleErscheintErstMitDerErstenZeile()
        => Assert.Equal(
            "{Binding HasAllowancesAndCharges, Converter={StaticResource BoolToVisibility}}",
            Grid().Attribute("Visibility")?.Value);

    /// <summary>
    /// Zwei gleiche Zugriffstasten setzen in WPF nur noch den Fokus. Die
    /// Tasten der Fußleiste („Zurück“, „Neue Rechnung“) müssen frei bleiben.
    /// </summary>
    [Fact]
    public void DieNeuenZugriffstastenSindFrei()
    {
        string[] keys = [.. AccessKeys("MainWindow.xaml"), .. AccessKeys("InvoiceDataView.xaml")];

        Assert.All(["b", "v", "l", "g", "f"], key => Assert.Single(keys, k => k == key));
    }

    private static IEnumerable<string> AccessKeys(string view)
        => Load(view).Descendants(Presentation + "Button")
            .Select(b => b.Attribute("Content")?.Value ?? string.Empty)
            .Where(content => content.Contains('_', StringComparison.Ordinal))
            .Select(content => content[content.IndexOf('_', StringComparison.Ordinal) + 1].ToString().ToLowerInvariant());

    private static XElement Grid()
        => Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "DataGrid"),
            g => g.Attribute(Xaml + "Name")?.Value == "RabattUndVersand");

    private static XDocument Load(string fileName)
        => XDocument.Load(ProjectFiles.With(".xaml").Single(p => Path.GetFileName(p) == fileName));

    private static string Source(string fileName)
        => File.ReadAllText(ProjectFiles.With(".cs").Single(p => Path.GetFileName(p) == fileName));
}
