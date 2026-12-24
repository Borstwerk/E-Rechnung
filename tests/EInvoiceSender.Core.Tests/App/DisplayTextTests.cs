using System.Xml;
using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Prüft, dass Texte und Zahlen der Oberfläche vollständig und deutsch
/// erscheinen. Beides fiel beim Windows-Test von 0.3.1 auf.
/// </summary>
public sealed class DisplayTextTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>
    /// Bindungen mit Zahlenformat richten sich nach <c>Language</c> und nicht
    /// nach den Windows-Einstellungen. Ohne Angabe gilt dort Englisch, und aus
    /// 525,00 wird 525.00. Der Wert vererbt sich vom Fenster auf den Inhalt.
    /// </summary>
    [Fact]
    public void JedesFensterZeigtZahlenInDeutscherSchreibweise()
    {
        (string Path, XElement Root)[] windows =
        [
            .. from path in ProjectFiles.With(".xaml")
               let root = Load(path).Root
               where root.Name == Presentation + "Window"
               select (ProjectFiles.Relative(path), root),
        ];

        Assert.NotEmpty(windows);
        Assert.Empty(windows.Where(w => w.Root.Attribute("Language")?.Value != "de-DE").Select(w => w.Path));
    }

    /// <summary>
    /// Ein waagerechtes <c>StackPanel</c> gibt seinem Inhalt unbegrenzt viel
    /// Breite. Ein Text darin bricht nie um, sondern läuft rechts aus dem
    /// Fenster – auch mit <c>TextWrapping="Wrap"</c>.
    /// </summary>
    [Fact]
    public void UmbrechenderTextStehtNieInEinemWaagerechtenStackPanel()
    {
        string[] cutOff =
        [
            .. from path in ProjectFiles.With(".xaml")
               from panel in Load(path).Descendants(Presentation + "StackPanel")
               where panel.Attribute("Orientation")?.Value == "Horizontal"
               from text in panel.Elements(Presentation + "TextBlock")
               where text.Attribute("TextWrapping")?.Value == "Wrap"
               select $"{ProjectFiles.Relative(path)}:{((IXmlLineInfo)text).LineNumber}",
        ];

        Assert.Empty(cutOff);
    }

    private static XDocument Load(string path) => XDocument.Load(path, LoadOptions.SetLineInfo);
}
