using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>ER-070-TAX-01 – „Lieferung nach“ in Schritt 2 und 3, geprüft im Quelltext.</summary>
public sealed class DeliveryPlaceFieldTests
{
    [Theory]
    [InlineData("Draft.DeliveryCountry", "AsksForDeliveryCountry")]
    [InlineData("Draft.DeliveryPostalCode", "AsksForDeliveryPlace")]
    [InlineData("Draft.DeliveryCity", "AsksForDeliveryPlace")]
    public void FeldErscheintNurWennEsGebrauchtWird(string binding, string condition)
    {
        XElement field = XDocument.Load(Path("Views/Steps/InvoiceDataView.xaml")).Descendants()
            .Single(element => element.Attributes().Any(attribute =>
                attribute.Name.LocalName is "Text" or "SelectedValue"
                && attribute.Value.StartsWith($"{{Binding {binding}", StringComparison.Ordinal)));

        Assert.Contains(field.Attributes(), attribute => attribute.Name.LocalName == "AutomationProperties.Name");
        Assert.Contains(
            field.Ancestors(),
            parent => parent.Attribute("Visibility")?.Value.Contains(condition, StringComparison.Ordinal) == true);
        Assert.Contains($"OnPropertyChanged(nameof({condition}));", Source("ViewModels/InvoiceDataViewModel.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void SchrittDreiNenntDenLieferort()
    {
        Assert.Contains("{Binding DeliveryText}", Source("Views/Steps/ReviewView.xaml"), StringComparison.Ordinal);
        Assert.Contains("OnPropertyChanged(nameof(DeliveryText));", Source("ViewModels/ReviewViewModel.cs"), StringComparison.Ordinal);
        Assert.Contains("OnPropertyChanged(nameof(HasDelivery));", Source("ViewModels/ReviewViewModel.cs"), StringComparison.Ordinal);
    }

    /// <summary>Die Begründungen stehen in einer Liste und brauchen einen eigenen Sprung.</summary>
    [Fact]
    public void ZumFeldErreichtAuchDieBegründung()
        => Assert.Contains(
            "Begründungen.MoveFocus(", Source("Views/Steps/InvoiceDataView.xaml.cs"), StringComparison.Ordinal);

    private static string Source(string file) => File.ReadAllText(Path(file));

    private static string Path(string file)
        => System.IO.Path.Combine(TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", file);
}
