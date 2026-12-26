using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Die Art der Rechnung in der Oberfläche (ER-050-TYP-01): wählbar in
/// Schritt 2, in Worten sichtbar in Schritt 3.
/// </summary>
public sealed class InvoiceKindFormTests
{
    /// <summary>
    /// Ein Record gibt sich sonst mit Typ und allen Feldern aus, und genau das
    /// läse ein Vorleseprogramm vor.
    /// </summary>
    [Theory]
    [InlineData("CodeChoice")]
    [InlineData("VatCategoryChoice")]
    [InlineData("InvoiceKindChoice")]
    [InlineData("AllowanceChargeKind")]
    public void AuswahllistenNennenVorleseprogrammenDenAngezeigtenText(string record)
    {
        string source = File.ReadAllText(ProjectFiles.With(".cs")
            .Single(path => Path.GetFileName(path) == "InvoiceDataViewModel.cs"));
        string body = source[source.IndexOf("record " + record + "(", StringComparison.Ordinal)..];

        Assert.Contains(
            "public override string ToString() => Display;", body[..body.IndexOf("\n}", StringComparison.Ordinal)],
            StringComparison.Ordinal);
    }

    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void DieArtIstAuswählbarUndStehtVorDerRechnungsnummer()
    {
        XElement[] inputs =
        [
            .. Load("InvoiceDataView.xaml").Descendants()
                .Where(e => e.Name == Presentation + "ComboBox" || e.Name == Presentation + "TextBox"),
        ];
        int kind = Array.FindIndex(inputs, e => e.Attribute("SelectedValue")?.Value == "{Binding Draft.Kind}");
        int number = Array.FindIndex(
            inputs,
            e => e.Attribute("Text")?.Value.StartsWith("{Binding Draft.InvoiceNumber,", StringComparison.Ordinal) == true);

        Assert.InRange(kind, 0, number - 1);
        Assert.Equal("Kind", inputs[kind].Attribute("SelectedValuePath")?.Value);
        Assert.Equal(
            "{x:Static vm:InvoiceDataViewModel.InvoiceKinds}", inputs[kind].Attribute("ItemsSource")?.Value);
    }

    /// <summary>Wer keine Korrektur schreibt, soll die Felder nicht sehen.</summary>
    [Theory]
    [InlineData("{Binding Draft.PrecedingInvoiceNumber, UpdateSourceTrigger=PropertyChanged}", "ShowsPrecedingInvoice")]
    [InlineData("{Binding Draft.PrecedingInvoiceDate, Converter={StaticResource DateOnly}}", "ShowsPrecedingInvoice")]
    [InlineData("{Binding Draft.DemandsAdditionalPayment}", "AsksForAdditionalPayment")]
    public void DieZusatzfelderErscheinenNurBeiBedarf(string binding, string visibleWhen)
    {
        XElement input = Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(), e => e.Attributes().Any(a => a.Value == binding));

        Assert.Contains(
            input.AncestorsAndSelf(),
            e => e.Attribute("Visibility")?.Value
                 == $"{{Binding {visibleWhen}, Converter={{StaticResource BoolToVisibility}}}}");
    }

    [Theory]
    [InlineData("InvoiceDataView.xaml", "{Binding KindHint}")]
    [InlineData("ReviewView.xaml", "{Binding KindText}")]
    [InlineData("ReviewView.xaml", "{Binding ReferenceText}")]
    [InlineData("ReviewView.xaml", "{Binding PaymentDirectionText}")]
    [InlineData("EInvoiceCheckWindow.xaml", "{Binding TypeCodeText}")]
    [InlineData("EInvoiceCheckWindow.xaml", "{Binding PrecedingInvoiceText}")]
    [InlineData("EInvoiceCheckWindow.xaml", "{Binding PaidAmountText}")]
    public void DieAngabenSindSichtbar(string view, string binding)
        => Assert.Contains(
            Load(view).Descendants(Presentation + "TextBlock"), e => e.Attribute("Text")?.Value == binding);

    /// <summary>Ohne Meldung zeigte Schritt 3 die Angaben des vorigen Belegs.</summary>
    [Theory]
    [InlineData("ReviewViewModel.cs", "KindText")]
    [InlineData("ReviewViewModel.cs", "ReferenceText")]
    [InlineData("ReviewViewModel.cs", "HasReference")]
    [InlineData("ReviewViewModel.cs", "PaymentDirectionText")]
    [InlineData("InvoiceDataViewModel.cs", "ShowsPrecedingInvoice")]
    [InlineData("InvoiceDataViewModel.cs", "KindHint")]
    [InlineData("InvoiceDataViewModel.cs", "PrecedingInvoiceNumberLabel")]
    [InlineData("InvoiceDataViewModel.cs", "AsksForAdditionalPayment")]
    public void EineÄnderungWirdGemeldet(string source, string property)
        => Assert.Contains($"OnPropertyChanged(nameof({property}))", Source(source), StringComparison.Ordinal);

    [Fact]
    public void DerMailEntwurfNutztDieFormulierungenDesKerns()
    {
        string source = Source("ResultViewModel.cs");

        Assert.Contains("InvoiceWording.MailSubject(invoice)", source, StringComparison.Ordinal);
        Assert.Contains("InvoiceWording.MailObject(invoice)", source, StringComparison.Ordinal);
    }

    private static XDocument Load(string fileName)
        => XDocument.Load(ProjectFiles.With(".xaml").Single(p => Path.GetFileName(p) == fileName));

    private static string Source(string fileName)
        => File.ReadAllText(ProjectFiles.With(".cs").Single(p => Path.GetFileName(p) == fileName));
}
