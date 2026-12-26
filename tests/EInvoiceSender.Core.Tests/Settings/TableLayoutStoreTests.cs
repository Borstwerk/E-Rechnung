using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Settings;

/// <summary>ER-060-TAB-01 – Die Datei mit den gemerkten Tabellenaufbauten.</summary>
public sealed class TableLayoutStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "einvoice-tabellenaufbau-" + Guid.NewGuid().ToString("N"));

    private readonly JsonSettingsStore _store;

    public TableLayoutStoreTests()
    {
        Directory.CreateDirectory(_directory);
        _store = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, _directory);
    }

    private string FilePath => Path.Combine(_directory, "tabellenaufbau.json");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FehlendeDateiHeißtKeineAufbauten()
        => Assert.Empty(await _store.LoadTableLayoutsAsync(Token));

    [Theory]
    [InlineData("{ BESCHÄDIGT")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""[{"Headings":[{"Text":"Kolli","Role":"GibtEsNicht"}],"SavedOn":"2026-12-26"}]""")]
    public async Task BeschädigteDateiVerhindertNichts(string content)
    {
        await File.WriteAllTextAsync(FilePath, content, Token);

        Assert.Empty(await _store.LoadTableLayoutsAsync(Token));

        await _store.SaveTableLayoutsAsync([Layout("Kolli")], Token);

        Assert.Single(await _store.LoadTableLayoutsAsync(Token));
    }

    /// <summary>Ein unbrauchbarer Eintrag nimmt die anderen nicht mit.</summary>
    [Theory]
    [InlineData("null")]
    [InlineData("""{"SavedOn":"2026-12-26"}""")]
    [InlineData("""{"Headings":null,"SavedOn":"2026-12-26"}""")]
    [InlineData("""{"Headings":[null],"SavedOn":"2026-12-26"}""")]
    [InlineData("""{"Headings":[{"Text":"Menge","Role":"Quantity"}],"SavedOn":"2026-12-26"}""")]
    [InlineData("""{"Headings":[{"Text":"Ware","Role":"Description"},{"Text":" ","Role":"Quantity"},{"Text":"Satz","Role":"UnitPrice"}],"SavedOn":"2026-12-26"}""")]
    [InlineData("""{"Headings":[{"Text":"Ware","Role":"Description"},{"Text":"Kolli","Role":"Quantity"},{"Text":"Satz","Role":99}],"SavedOn":"2026-12-26"}""")]
    public async Task UnvollständigerEintragZähltNicht(string entry)
    {
        await _store.SaveTableLayoutsAsync([Layout("Kolli")], Token);
        string valid = (await File.ReadAllTextAsync(FilePath, Token)).Trim()[1..^1];
        await File.WriteAllTextAsync(FilePath, $"[{entry},{valid}]", Token);

        Assert.Equal("Ware | Kolli | Satz", Assert.Single(await _store.LoadTableLayoutsAsync(Token)).HeadingText);
    }

    /// <summary>
    /// Der Inhalt wird vollständig verglichen. Käme je ein Feld dazu, etwa ein
    /// Dateiname, fiele es hier auf.
    /// </summary>
    [Fact]
    public async Task GespeichertWerdenNurÜberschriftenZuordnungUndDatum()
    {
        await _store.SaveTableLayoutsAsync([Layout("Kolli")], Token);

        const string expected = """
            [
              {
                "Headings": [
                  {
                    "Text": "Ware",
                    "Role": "Description"
                  },
                  {
                    "Text": "Kolli",
                    "Role": "Quantity"
                  },
                  {
                    "Text": "Satz",
                    "Role": "UnitPrice"
                  }
                ],
                "SavedOn": "2026-12-26"
              }
            ]
            """;

        Assert.Equal(expected.ReplaceLineEndings(), (await File.ReadAllTextAsync(FilePath, Token)).ReplaceLineEndings());
    }

    [Fact]
    public async Task FirmenvorlageUndEinstellungenBleibenUnberührt()
    {
        await _store.SaveTemplateAsync(new CompanyTemplate { SellerName = "Eigene Firma" }, Token);
        await _store.SaveSettingsAsync(new ApplicationSettings { RemindOfNewVersions = false }, Token);
        string[] before = [.. await Task.WhenAll(OtherFiles().Select(path => File.ReadAllTextAsync(path, Token)))];

        await _store.SaveTableLayoutsAsync([Layout("Kolli")], Token);
        await _store.SaveTableLayoutsAsync([], Token);

        Assert.Equal(2, before.Length);
        Assert.Equal(before, await Task.WhenAll(OtherFiles().Select(path => File.ReadAllTextAsync(path, Token))));

        IEnumerable<string> OtherFiles()
            => Directory.EnumerateFiles(_directory).Where(path => path != FilePath).Order(StringComparer.Ordinal);
    }

    // ------------------------------------------------------- Liste und Grenze

    [Fact]
    public void DieselbenÜberschriftenErsetzenDenAltenEintrag()
    {
        TableLayout old = Layout("Kolli");
        TableLayout changed = old with
        {
            Headings = [.. old.Headings.Select(heading => heading with { Text = heading.Text.ToUpperInvariant() })],
            SavedOn = new DateOnly(2027, 1, 2),
        };

        Assert.Same(old, TableLayouts.Find([Layout("Karton"), old], changed));
        Assert.Equal([Layout("Karton").HeadingText, changed.HeadingText],
            TableLayouts.Remember([Layout("Karton"), old], changed).Select(layout => layout.HeadingText));
        Assert.Null(TableLayouts.Find([old], Layout("Karton")));
    }

    [Fact]
    public void NurEineAndereZuordnungBrauchtEineRückfrage()
    {
        TableLayout old = Layout("Kolli");
        TableLayout swapped = old with { Headings = [old.Headings[0], old.Headings[2], old.Headings[1]] };
        TableLayout reassigned = old with
        {
            Headings = [old.Headings[0], old.Headings[1] with { Role = ColumnRole.Unit }, old.Headings[2]],
        };

        Assert.False(TableLayouts.ChangesExisting([old], Layout("Kolli") with { SavedOn = new DateOnly(2027, 1, 2) }));
        Assert.True(TableLayouts.ChangesExisting([old], reassigned));

        // Eine andere Reihenfolge ist ein anderer Kopf.
        Assert.False(TableLayouts.ChangesExisting([old], swapped));
    }

    [Fact]
    public void LöschenEntferntGenauEinenEintrag()
    {
        TableLayout first = Layout("Kolli");
        TableLayout second = first with { SavedOn = new DateOnly(2027, 1, 2) };
        TableLayout other = Layout("Karton");

        Assert.Equal([first, other], TableLayouts.Remove([first, second, other], second));
        Assert.Equal([first, other], TableLayouts.Remove([first, other], second));

        // Nach dem Neuladen ist es ein anderes Objekt mit demselben Inhalt.
        Assert.Equal([other], TableLayouts.Remove([first, other], Layout("Kolli")));
        Assert.Single(TableLayouts.Remove([first, first], first));
    }

    [Fact]
    public void DerEinundzwanzigsteAufbauPasstNichtMehrHinein()
    {
        IReadOnlyList<TableLayout> full =
            [.. Enumerable.Range(1, TableLayouts.MaximumCount).Select(index => Layout($"Kolli{index}"))];

        Assert.Equal(20, full.Count);
        Assert.False(TableLayouts.HasRoomFor(full, Layout("Karton")));
        Assert.Throws<InvalidOperationException>(() => TableLayouts.Remember(full, Layout("Karton")));

        // Ersetzen geht auch bei voller Liste, denn es kommt keiner dazu.
        Assert.True(TableLayouts.HasRoomFor(full, Layout("Kolli7")));
        Assert.Equal(20, TableLayouts.Remember(full, Layout("Kolli7")).Count);
        Assert.Equal(20, TableLayouts.Usable([.. full, Layout("Karton")]).Count);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static TableLayout Layout(string quantity) => new()
    {
        Headings =
        [
            new TableHeading("Ware", ColumnRole.Description),
            new TableHeading(quantity, ColumnRole.Quantity),
            new TableHeading("Satz", ColumnRole.UnitPrice),
        ],
        SavedOn = new DateOnly(2026, 12, 26),
    };
}
