using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>Anzahlungen in Schritt 2 und 3 (ER-050-PAY-01).</summary>
public sealed class PrepaymentFormTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void DieTabelleErscheintErstMitDerErstenZeile()
    {
        XElement grid = Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "DataGrid"),
            g => g.Attribute(Xaml + "Name")?.Value == "Anzahlungen");

        Assert.Equal("{Binding Draft.Prepayments}", grid.Attribute("ItemsSource")?.Value);
        Assert.Equal(
            "{Binding HasPrepayments, Converter={StaticResource BoolToVisibility}}",
            grid.Attribute("Visibility")?.Value);
        Assert.Equal(
            "True",
            Assert.Single(grid.Descendants(), c => c.Attribute("Header")?.Value == "Brutto €")
                .Attribute("IsReadOnly")?.Value);
    }

    [Theory]
    [InlineData("AddPrepaymentCommand")]
    [InlineData("RemovePrepaymentCommand")]
    public void JedeSchaltflächeSchließtDieBearbeitungAb(string command)
    {
        XElement button = Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "Button"),
            b => b.Attribute("Command")?.Value == $"{{Binding {command}}}");

        Assert.Equal("OnLineActionClicked", button.Attribute("Click")?.Value);
        Assert.Contains(
            "Anzahlungen.CommitEdit(DataGridEditingUnit.Row",
            Source("InvoiceDataView.xaml.cs"),
            StringComparison.Ordinal);
    }

    /// <summary>Was in die E-Rechnung geht, liest der Anwender vorher.</summary>
    [Theory]
    [InlineData("InvoiceDataView.xaml", "{Binding PrepaymentText}")]
    [InlineData("InvoiceDataView.xaml", "{Binding Totals.PaidAmount, StringFormat=N2}")]
    [InlineData("ReviewView.xaml", "{Binding PrepaymentText}")]
    public void TextUndSummeSindSichtbar(string view, string binding)
        => Assert.Contains(
            Load(view).Descendants(Presentation + "TextBlock"), e => e.Attribute("Text")?.Value == binding);

    [Theory]
    [InlineData("InvoiceDataViewModel.cs", "Draft.Prepayments.CollectionChanged +=")]
    [InlineData("InvoiceDataViewModel.cs", "OnPropertyChanged(nameof(HasPrepayments))")]
    [InlineData("InvoiceDataViewModel.cs", "OnPropertyChanged(nameof(PrepaymentText))")]
    [InlineData("ReviewViewModel.cs", "OnPropertyChanged(nameof(HasPrepayments))")]
    [InlineData("ReviewViewModel.cs", "OnPropertyChanged(nameof(PrepaymentText))")]
    public void ÄnderungenWerdenGemeldet(string source, string expected)
        => Assert.Contains(expected, Source(source), StringComparison.Ordinal);

    private static XDocument Load(string fileName)
        => XDocument.Load(ProjectFiles.With(".xaml").Single(p => Path.GetFileName(p) == fileName));

    private static string Source(string fileName)
        => File.ReadAllText(ProjectFiles.With(".cs").Single(p => Path.GetFileName(p) == fileName));
}
