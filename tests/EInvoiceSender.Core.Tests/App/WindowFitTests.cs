using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-060-FIX-03 – kein Fenster ist beim Öffnen größer als der Bildschirm.
/// Ein Full-HD-Laptop mit 150 % Skalierung hat nur 672 Einheiten Höhe; das
/// Hauptfenster ist auf 860 ausgelegt.
/// </summary>
public sealed class WindowFitTests
{
    [Fact]
    public void JedesFensterMitFesterHöhePasstSichDemBildschirmAn()
    {
        string[] windows =
        [
            .. ProjectFiles.With(".xaml")
                .Where(path => XDocument.Load(path).Root is { Name.LocalName: "Window" } root
                               && root.Attribute("Height") is not null),
        ];

        Assert.True(windows.Length >= 5, $"Nur {windows.Length} Fenster gefunden.");
        Assert.All(windows, path => Assert.Matches(
            @"InitializeComponent\(\);\s+WindowFit\.ToWorkArea\(this\);", File.ReadAllText(path + ".cs")));
    }
}
