using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-060-TAB-01 – das Fenster „Spalten zuordnen“ und sein Knopf in Schritt 2.
/// Geprüft wird der Quelltext; das laufende Fenster gehört zur Abnahme unter
/// Windows.
/// </summary>
public sealed class TableAssignmentWindowTests
{
    private const string Window = "Views/Dialogs/TableAssignmentWindow.xaml";
    private const string Settings = "Views/Dialogs/SettingsWindow.xaml";

    private static readonly string[] Controls =
        ["Button", "ComboBox", "ListBox", "DataGrid", "CheckBox", "TextBox", "ItemsControl"];

    [Fact]
    public void DerKnopfStehtInSchrittZweiNurBeiUnbekannterTabelle()
    {
        XElement button = Elements("Views/Steps/InvoiceDataView.xaml", "Button")
            .Single(element => Value(element, "Click") == "OnAssignColumnsClicked");

        Assert.Equal("Spalten _zuordnen", Value(button, "Content"));
        Assert.Contains(
            button.Ancestors(), parent => Value(parent, "Visibility")?.Contains("OffersTableAssignment", StringComparison.Ordinal) == true);
    }

    /// <summary>Ohne Namen sagt ein Vorleseprogramm nur „Kombinationsfeld“.</summary>
    [Theory]
    [InlineData(Window)]
    [InlineData(Settings)]
    public void JedesBedienelementHatEinenNamenFürVorleseprogramme(string view)
    {
        string[] unnamed =
        [
            .. Controls.SelectMany(name => Elements(view, name))
                .Where(element => element.Name.LocalName == "Button"
                    ? Value(element, "Content") is null
                    : Value(element, "AutomationProperties.Name") is null)
                .Select(element => element.ToString()),
        ];

        Assert.Empty(unnamed);
    }

    /// <summary>In der Liste steht jede Überschrift mehrfach. „Trennen“ allein sagt nicht, welche.</summary>
    [Fact]
    public void KnöpfeInListenNennenIhrenEintrag()
        => Assert.All(
            Elements(Window, "Button").Concat(Elements(Settings, "Button"))
                .Where(button => button.Ancestors().Any(parent => parent.Name.LocalName == "DataTemplate")),
            button => Assert.StartsWith("{Binding ", Value(button, "AutomationProperties.Name"), StringComparison.Ordinal));

    /// <summary>
    /// Ein einzelner TabIndex zöge das Element vor alle anderen. Ohne ihn geht
    /// die Tastatur von oben nach unten.
    /// </summary>
    [Fact]
    public void DieTastaturGehtVonObenNachUnten()
        => Assert.DoesNotContain(
            Document(Window).Descendants(), element => Value(element, "TabIndex") is not null);

    [Fact]
    public void ZeilenMitBetragSindGesperrt()
        => Assert.Contains(
            Elements(Window, "Setter"),
            setter => Value(setter, "Property") == "IsEnabled" && Value(setter, "Value") == "{Binding CanBeHeading}");

    [Fact]
    public void MerkenIstNichtVorausgewählt()
    {
        string code = File.ReadAllText(Path("ViewModels/TableAssignmentViewModel.cs"));

        Assert.Contains("private bool _remembersLayout;", code, StringComparison.Ordinal);
        Assert.DoesNotContain("RemembersLayout = true", code, StringComparison.Ordinal);
        Assert.Contains(Elements(Window, "CheckBox"), box => Value(box, "IsChecked") == "{Binding RemembersLayout}");
    }

    /// <summary>Beim Merken steht dabei, was gespeichert wird.</summary>
    [Fact]
    public void DasFensterSagtWasGespeichertWird()
        => Assert.Contains(
            "Gespeichert werden nur die Überschriften, ihre Zuordnung und das heutige Datum",
            Value(Elements(Window, "CheckBox").Single().Elements().Single(), "Text"),
            StringComparison.Ordinal);

    private static XDocument Document(string view) => XDocument.Load(Path(view));

    private static IEnumerable<XElement> Elements(string view, string name)
        => Document(view).Descendants().Where(element => element.Name.LocalName == name);

    private static string? Value(XElement element, string attribute)
        => element.Attributes().FirstOrDefault(item => item.Name.LocalName == attribute)?.Value;

    private static string Path(string view)
        => System.IO.Path.Combine(TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", view);
}
