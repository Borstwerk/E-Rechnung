using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-071-UI-01 – Mit Tab durch die Tabellen in Schritt 2, geprüft im Quelltext.
///
/// Zellen tragen keinen <c>TabIndex</c>. Ohne eigene Tab-Ordnung der Tabelle
/// stellt WPF sie ans Ende des Formulars: Von oben überspringt Tab die
/// Tabelle, und aus ihr heraus springt er an den Anfang.
/// </summary>
public sealed class InvoiceDataTabOrderTests
{
    [Fact]
    public void JedeTabelleHatEineEigeneTabOrdnung()
    {
        XElement[] tables =
        [
            .. XDocument.Load(Path.Combine(
                    TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", "Views", "Steps", "InvoiceDataView.xaml"))
                .Descendants().Where(element => element.Name.LocalName == "DataGrid"),
        ];

        Assert.Equal(3, tables.Length);
        Assert.All(tables, table =>
        {
            Assert.Equal("Local", table.Attribute("KeyboardNavigation.TabNavigation")?.Value);
            Assert.NotNull(table.Attribute("TabIndex"));
        });
    }
}
