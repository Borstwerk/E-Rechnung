using System.Xml.Linq;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Tests.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Die Pflichtangaben für Behörden in Schritt 2 und den Einstellungen
/// (ER-040-FLD-01). Geprüft wird auf Quelltextebene, weil sich das
/// Anwendungsprojekt nicht referenzieren lässt.
/// </summary>
public sealed class XRechnungFieldTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Theory]
    [InlineData("SellerContactName", "Ansprechpartner")]
    [InlineData("SellerContactPhone", "Telefon")]
    public void AnsprechpartnerUndTelefonStehenImFormularUndInDenEinstellungen(string property, string label)
    {
        XDocument form = Load("InvoiceDataView.xaml");
        XDocument settings = Load("SettingsWindow.xaml");

        Assert.Contains(Bindings(form), v => v.Contains(
            $"Draft.{property}, UpdateSourceTrigger=PropertyChanged", StringComparison.Ordinal));
        Assert.Contains(Bindings(settings), v => v.Contains(
            $"{property}, UpdateSourceTrigger=PropertyChanged", StringComparison.Ordinal));
        Assert.Contains(form.Descendants(Presentation + "TextBlock"), t => t.Attribute("Text")?.Value == label);
        Assert.Contains(settings.Descendants(Presentation + "TextBlock"), t => t.Attribute("Text")?.Value == label);

        string model = Source("SettingsViewModel.cs");
        Assert.Contains($"{property} = template.{property} ?? string.Empty;", model, StringComparison.Ordinal);
        Assert.Contains($"{property} = Blank({property}),", model, StringComparison.Ordinal);
    }

    [Fact]
    public void DieBeschriftungDerReferenzRichtetSichNachDemFormat()
    {
        Assert.Contains(Bindings(Load("InvoiceDataView.xaml")), v => v == "{Binding BuyerReferenceLabel}");

        string model = Source("InvoiceDataViewModel.cs");
        Assert.Contains("Leitweg-ID oder Referenz", model, StringComparison.Ordinal);
        Assert.Contains("Kundenreferenz (freiwillig)", model, StringComparison.Ordinal);
        Assert.Contains("_service.ValidateInvoice(invoice, Draft.OutputFormat)", model, StringComparison.Ordinal);
    }

    /// <summary>„Zum Feld“ führt nur zu Feldern, die es in Schritt 2 wirklich gibt.</summary>
    [Fact]
    public void JedesErreichbareFeldIstInSchritt2Gebunden()
    {
        string[] bindings = [.. Bindings(Load("InvoiceDataView.xaml"))];

        string[] missing =
        [
            .. DraftFieldPaths.Properties.Where(property => !bindings.Any(v =>
                v.StartsWith($"{{Binding Draft.{property},", StringComparison.Ordinal)
                || v == $"{{Binding Draft.{property}}}")),
        ];

        Assert.Empty(missing);
    }

    [Fact]
    public void JedePflichtangabeDerXRechnungFührtZuIhremFeld()
    {
        string[] unreachable =
        [
            .. XRechnungRuleTests.MissingValues
                .Select(row => row.Data.Item2)
                .Where(path => DraftFieldPaths.PropertyFor(path) is null),
        ];

        Assert.Empty(unreachable);
        Assert.Null(DraftFieldPaths.PropertyFor("Lines[0].Unit"));
        Assert.Null(DraftFieldPaths.PropertyFor(null));
    }

    private static IEnumerable<string> Bindings(XDocument view)
        => view.Descendants().Attributes().Select(attribute => attribute.Value);

    private static XDocument Load(string fileName)
        => XDocument.Load(ProjectFiles.With(".xaml").Single(path => Path.GetFileName(path) == fileName));

    private static string Source(string fileName)
        => File.ReadAllText(ProjectFiles.With(".cs").Single(path => Path.GetFileName(path) == fileName));
}
