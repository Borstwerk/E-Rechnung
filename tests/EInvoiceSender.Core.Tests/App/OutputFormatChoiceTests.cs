using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Die Wahl des Ausgabeformats in der Oberfläche (ER-040-OUT-01). Auf
/// Quelltextebene, weil sich das Anwendungsprojekt nicht referenzieren lässt;
/// das Verhalten belegen die Dienst-Tests und der Durchgang in der Anwendung.
/// </summary>
public sealed class OutputFormatChoiceTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Theory]
    [InlineData("ZUGFeRD-PDF", "{Binding IsZugferd}", "{Binding ZugferdAvailable}")]
    [InlineData("XRechnung (XML für Behörden)", "{Binding IsXRechnung}", null)]
    public void Schritt2BietetBeideFormateAn(string content, string isChecked, string? isEnabled)
    {
        XElement button = Assert.Single(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "RadioButton"),
            element => element.Attribute("Content")?.Value == content);

        Assert.Equal(isChecked, button.Attribute("IsChecked")?.Value);
        Assert.Equal(isEnabled, button.Attribute("IsEnabled")?.Value);
        Assert.Contains(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "TextBlock"),
            text => text.Attribute("Text")?.Value == "{Binding OutputFormatHint}");
    }

    /// <summary>
    /// Schritt 1 bietet die XRechnung an, wenn die PDF nur zum Einbetten nicht
    /// taugt. Gewählt wird sie mit einem eigenen Klick.
    /// </summary>
    [Fact]
    public void Schritt1BietetDieXRechnungAlsAuswegAn()
    {
        XElement button = Assert.Single(
            Load("PdfSelectionView.xaml").Descendants(Presentation + "Button"),
            element => element.Attribute("Command")?.Value == "{Binding ConfirmXmlOnlyCommand}");

        Assert.Contains(
            button.Ancestors(Presentation + "Border").Attributes("Visibility"),
            attribute => attribute.Value.Contains("ShowsXmlOnlyOffer", StringComparison.Ordinal));

        string model = Source("PdfSelectionViewModel.cs");
        Assert.Contains("Report?.AllowsXmlOnly == true && XmlOnlyConfirmed", model, StringComparison.Ordinal);

        // Jede neue Datei stellt die Frage neu.
        Assert.Equal(2, model.Split("XmlOnlyConfirmed = false;").Length - 1);
    }

    /// <summary>Text aus einer PDF mit Rechteeinschränkung wird nicht ausgelesen.</summary>
    [Fact]
    public void AusEinerRechtebeschränktenPdfWirdNichtsGelesen()
        => Assert.Contains(
            "Detection is null && !Report!.IsEncrypted", Source("PdfSelectionViewModel.cs"), StringComparison.Ordinal);

    [Fact]
    public void DasGewählteFormatErreichtPrüfungKontrolleUndErzeugung()
    {
        string model = Source("MainViewModel.cs");

        Assert.Contains("InvoiceData.LimitFormats(zugferdAvailable: !PdfSelection.XmlOnlyAccepted);",
            model, StringComparison.Ordinal);
        Assert.Contains("Format: Review.Format", model, StringComparison.Ordinal);

        // Ohne Einbetten wird auch keine vorhandene Rechnung ersetzt.
        Assert.Contains(
            "InvoiceData.Draft.OutputFormat == EInvoiceFormat.Zugferd\n"
            + "                && PdfSelection.Report?.HasExistingInvoice == true",
            model.ReplaceLineEndings("\n"), StringComparison.Ordinal);

        Assert.Contains(
            Load("ReviewView.xaml").Descendants(Presentation + "TextBlock"),
            text => text.Attribute("Text")?.Value == "{Binding FormatText}");
    }

    /// <summary>ER-040-DET-01: Eine Leitweg-ID führt zu einem Hinweis, nicht zum Umschalten.</summary>
    [Fact]
    public void EineLeitwegIdFührtNurZuEinemHinweis()
    {
        Assert.Contains(
            Load("InvoiceDataView.xaml").Descendants(Presentation + "TextBlock"),
            text => text.Attribute("Visibility")?.Value.Contains("SuggestsXRechnung", StringComparison.Ordinal) == true
                    && text.Attribute("Text")?.Value.Contains("Leitweg-ID", StringComparison.Ordinal) == true);
        Assert.Contains(
            "SuggestsXRechnung => IsZugferd && LeitwegId.IsValid(Draft.BuyerReference);",
            Source("InvoiceDataViewModel.cs"), StringComparison.Ordinal);
    }

    /// <summary>ER-040-MAIL-01: Der Entwurf folgt dem Format, der Versand bleibt beim Nutzer.</summary>
    [Fact]
    public void DerEntwurfTrägtDieErzeugteDateiUndErklärtDenVersand()
    {
        Assert.Contains(
            "Attachments: [EmailAttachment.ForInvoice(Result.Format, Path.GetFileName(outputFile.FullPath), content)]",
            Source("ResultViewModel.cs"), StringComparison.Ordinal);

        XElement hint = Assert.Single(
            Load("ResultView.xaml").Descendants(Presentation + "TextBlock"),
            text => text.Attribute("Visibility")?.Value.Contains("IsXRechnung", StringComparison.Ordinal) == true);

        Assert.Contains("Anmeldung", hint.Attribute("Text")!.Value, StringComparison.Ordinal);
        Assert.Contains("selbst", hint.Attribute("Text")!.Value, StringComparison.Ordinal);
    }

    /// <summary>ER-040-CHK-01: Das Prüffenster öffnet auch einzelne XML-Dateien.</summary>
    [Fact]
    public void DasPrüffensterBietetPdfUndXmlAn()
    {
        Assert.Contains(
            "*.pdf;*.xml", Source("EInvoiceCheckWindow.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("XRechnung", Source("EInvoiceCheckViewModel.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void NachNeuerRechnungIstZugferdWiederWählbar()
    {
        string model = Source("InvoiceDataViewModel.cs").ReplaceLineEndings("\n");
        string reset = model[model.IndexOf("public void Reset()", StringComparison.Ordinal)..];

        Assert.Contains("ZugferdAvailable = true;", reset[..reset.IndexOf("\n    }", StringComparison.Ordinal)],
            StringComparison.Ordinal);
    }

    private static XDocument Load(string fileName)
        => XDocument.Load(ProjectFiles.With(".xaml").Single(path => Path.GetFileName(path) == fileName));

    private static string Source(string fileName)
        => File.ReadAllText(ProjectFiles.With(".cs").Single(path => Path.GetFileName(path) == fileName));
}
