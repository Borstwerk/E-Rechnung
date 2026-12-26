using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-070-KAE-01 – das Kästchen in Schritt 2, die Liste in den Einstellungen
/// und die Reihenfolge im Ablauf. Geprüft wird der Quelltext; das laufende
/// Fenster gehört zur Abnahme unter Windows.
/// </summary>
public sealed class BuyerMemoryViewTests
{
    private const string Form = "Views/Steps/InvoiceDataView.xaml";
    private const string Settings = "Views/Dialogs/SettingsWindow.xaml";

    [Fact]
    public void DasKästchenStehtBeimKäuferUndSagtWasGespeichertWird()
    {
        XElement box = Elements(Form, "CheckBox")
            .Single(element => Value(element, "IsChecked") == "{Binding BuyerMemory.IsRequested}");

        Assert.Equal("Angaben zu diesem Käufer merken", Value(box, "Content"));
        Assert.Equal("Angaben zu diesem Käufer merken", Value(box, "AutomationProperties.Name"));
        Assert.Equal("{Binding BuyerMemory.CanRemember}", Value(box, "IsEnabled"));
        Assert.Contains(box.Parent!.Elements(), element => Value(element, "Text") == "Käufer (Empfänger)");
        Assert.Contains(box.Parent.Elements(), element => Value(element, "Text") == "{Binding BuyerMemory.Hint}");
        Assert.Contains(box.Parent.Elements(), element => Value(element, "Text") == "{Binding BuyerMemory.Differences}");
    }

    /// <summary>An jedem Feld, das gefüllt werden kann, steht seine Herkunft.</summary>
    [Theory]
    [InlineData("BuyerCountry")]
    [InlineData("BuyerVatId")]
    [InlineData("BuyerEmail")]
    [InlineData("SellerIdentifier")]
    [InlineData("BuyerReference")]
    public void JedesGemerkteFeldZeigtSeineHerkunft(string field)
    {
        Assert.Contains(
            Elements(Form, "TextBlock"),
            element => Value(element, "Text") == "{Binding Draft.Origins, Converter={StaticResource FieldOrigin}, ConverterParameter=" + field + "}");
        Assert.Contains(
            "FieldOrigin.Remembered => \"✓ gemerkt\"", Source("Converters/FieldOriginConverter.cs"), StringComparison.Ordinal);
    }

    /// <summary>Alles, was gefüllt werden kann, steht in Schritt 3 noch einmal zum Vergleichen.</summary>
    [Theory]
    [InlineData("BuyerCountryText")]
    [InlineData("BuyerVatIdText")]
    [InlineData("BuyerEmailText")]
    [InlineData("SupplierNumberText")]
    [InlineData("BuyerReferenceText")]
    public void SchrittDreiZeigtJedesGemerkteFeld(string property)
    {
        Assert.Contains(
            Elements("Views/Steps/ReviewView.xaml", "TextBlock"),
            element => Value(element, "Text") == "{Binding " + property + "}");
        Assert.Contains(
            $"OnPropertyChanged(nameof({property}));", Source("ViewModels/ReviewViewModel.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void GefülltWirdNachDerPdf()
    {
        string main = Source("ViewModels/MainViewModel.cs");
        string form = Source("ViewModels/InvoiceDataViewModel.cs");

        AssertInOrder(main, "await PrefillFromDetectionAsync(", "BuyerMemory.LoadAsync(", "CurrentStep = WizardStep.EnterData");
        AssertInOrder(form, "Prefill = DraftPrefiller.Apply(", "BuyerMemory.Refresh();");
        AssertInOrder(form, "Draft.Reset();", "BuyerMemory.Reset();");
    }

    /// <summary>Eine abgebrochene oder fehlgeschlagene Rechnung hinterlässt nichts.</summary>
    [Fact]
    public void GespeichertWirdErstNachDemErzeugen()
    {
        string main = Source("ViewModels/MainViewModel.cs");

        Assert.Single(Occurrences(main, "BuyerMemory.SaveAsync("));
        AssertInOrder(main, "if (result.Succeeded)", "BuyerMemory.SaveAsync(", "result.Canceled");
        Assert.DoesNotContain(
            "BuyerMemory.SaveAsync(", Source("ViewModels/InvoiceDataViewModel.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void DieEinstellungenKönnenNurLöschen()
    {
        string[] commands =
        [
            .. Elements(Settings, "Button").Select(button => Value(button, "Command")).OfType<string>()
                .Where(command => command.Contains("Buyer", StringComparison.Ordinal)),
        ];

        Assert.Equal(2, commands.Length);
        Assert.All(commands, command => Assert.Contains("Delete", command, StringComparison.Ordinal));
        Assert.DoesNotContain(
            Elements(Settings, "TextBox"), box => Value(box, "Text")?.Contains("Buyer", StringComparison.Ordinal) == true);
    }

    /// <summary>Ohne Rückfrage aus dem Fenster wird nichts auf einmal gelöscht.</summary>
    [Fact]
    public void AlleLöschenFragtNach()
    {
        AssertInOrder(
            Source("ViewModels/SettingsViewModel.cs"),
            "Task DeleteAllBuyersAsync(", "ConfirmDeletingBuyers?.Invoke(BuyerRows.Count) != true", "return;", "KeepBuyersAsync(_ => []");
        Assert.Contains(
            "viewModel.ConfirmDeletingBuyers = ConfirmDeletingBuyers;",
            Source("Views/Dialogs/SettingsWindow.xaml.cs"),
            StringComparison.Ordinal);
    }

    /// <summary>Weder die Fehlermeldung für GitHub noch das Log erfahren etwas über Käufer.</summary>
    [Fact]
    public void DerProblemberichtKenntKeineKäufer()
        => Assert.DoesNotContain(
            Directory.GetFiles(
                System.IO.Path.Combine(TestPaths.RepositoryRoot, "src", "EInvoiceSender.Core", "Diagnostics"), "*.cs"),
            file => File.ReadAllText(file) is var text
                    && (text.Contains("RememberedBuyer", StringComparison.Ordinal)
                        || text.Contains("BuyerMemory", StringComparison.Ordinal)
                        || text.Contains("LoadBuyers", StringComparison.Ordinal)));

    private static void AssertInOrder(string source, params string[] parts)
    {
        int position = 0;

        foreach (string part in parts)
        {
            int found = source.IndexOf(part, position, StringComparison.Ordinal);

            Assert.True(found >= 0, $"„{part}“ fehlt oder steht an der falschen Stelle.");
            position = found + part.Length;
        }
    }

    private static IEnumerable<int> Occurrences(string source, string part)
        => Enumerable.Range(0, source.Length)
            .Where(index => string.CompareOrdinal(source, index, part, 0, part.Length) == 0);

    private static IEnumerable<XElement> Elements(string view, string name)
        => XDocument.Load(Path(view)).Descendants().Where(element => element.Name.LocalName == name);

    private static string? Value(XElement element, string attribute)
        => element.Attributes().FirstOrDefault(item => item.Name.LocalName == attribute)?.Value;

    private static string Source(string file) => File.ReadAllText(Path(file));

    private static string Path(string file)
        => System.IO.Path.Combine(TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", file);
}
