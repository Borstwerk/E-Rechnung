using System.Xml.Linq;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>Sichert die sichtbaren Buyer-Zusatzfelder in Schritt 2 und 3.</summary>
public sealed class BuyerFieldPresentationTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void SchrittZweiBindetLandVatUndMailWeiterhinDirektAnDenDraft()
    {
        XDocument view = Load("InvoiceDataView.xaml");
        string[] bindings =
        [
            .. view.Descendants()
                .Attributes()
                .Select(attribute => attribute.Value),
        ];

        Assert.Contains(bindings, value => value.Contains("Draft.BuyerCountry", StringComparison.Ordinal));
        Assert.Contains(bindings, value => value.Contains("Draft.BuyerVatId", StringComparison.Ordinal));
        Assert.Contains(bindings, value => value.Contains("Draft.BuyerEmail", StringComparison.Ordinal));
    }

    /// <summary>ER-050-BUY-01: Das Land steht auf Inlandsrechnungen fast nie.</summary>
    [Fact]
    public void DeutschlandLässtSichMitEinemKlickEintragen()
    {
        XElement button = Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "Button"),
            element => element.Attribute("Command")?.Value == "{Binding SetBuyerCountryToGermanyCommand}");

        Assert.Equal("Deu_tschland", button.Attribute("Content")?.Value);
        Assert.Equal(
            "{Binding IsBuyerCountryEmpty, Converter={StaticResource BoolToVisibility}}",
            button.Attribute("Visibility")?.Value);

        string source = File.ReadAllText(ProjectFiles.With(".cs")
            .Single(path => Path.GetFileName(path) == "InvoiceDataViewModel.cs"));

        Assert.Contains(
            "public void SetBuyerCountryToGermany() => Draft.BuyerCountry = \"DE\";", source, StringComparison.Ordinal);
        Assert.Contains("OnPropertyChanged(nameof(IsBuyerCountryEmpty))", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// DEC-008: Von selbst wird das Land nicht ergänzt, auch nicht nach dem
    /// Lesen einer PDF. Der Knopf zählt dagegen als eigene Eingabe.
    /// </summary>
    [Fact]
    public void OhneKnopfdruckBleibtDasLandLeer()
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, new InvoiceDetectionResult
        {
            HasUsableText = true,
            Buyer = new DetectedParty { City = new DetectedValue<string>("Hamburg", DetectionConfidence.High) },
        });

        Assert.Empty(draft.BuyerCountry);
        Assert.Contains(draft.TryBuildInvoice(out _).Findings, finding => finding.Message.StartsWith("Das Land des Rechnungsempfängers fehlt", StringComparison.Ordinal));

        draft.BuyerCountry = "DE";
        Assert.Equal(FieldOrigin.Manual, draft.OriginOf(nameof(draft.BuyerCountry)));
    }

    [Fact]
    public void SchrittDreiZeigtLandVatUndMailAlsKerndaten()
    {
        XDocument view = Load("ReviewView.xaml");
        XElement grid = Assert.Single(
            view.Descendants(Presentation + "UniformGrid"),
            element => element.Descendants(Presentation + "TextBlock")
                .Any(text => text.Attribute("Text")?.Value == "Käufer"));
        string content = grid.ToString(SaveOptions.DisableFormatting);

        Assert.Contains("BuyerCountryText", content, StringComparison.Ordinal);
        Assert.Contains("BuyerVatIdText", content, StringComparison.Ordinal);
        Assert.Contains("BuyerEmailText", content, StringComparison.Ordinal);
    }

    [Fact]
    public void ErgebnisVerwendetBuyerEmailFürDenBestehendenEmlEmpfängerweg()
    {
        string source = File.ReadAllText(ProjectFiles.With(".cs")
            .Single(path => Path.GetFileName(path) == "ResultViewModel.cs"));

        Assert.Contains("EmailRecipient = invoice.Buyer.Email ?? string.Empty", source,
            StringComparison.Ordinal);
        Assert.Contains(
            "To: string.IsNullOrWhiteSpace(EmailRecipient) ? [] : [EmailRecipient]",
            source,
            StringComparison.Ordinal);
    }

    private static XDocument Load(string fileName)
        => XDocument.Load(ProjectFiles.With(".xaml")
            .Single(path => Path.GetFileName(path) == fileName));
}
