using System.Text;
using System.Text.Json;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Settings;

/// <summary>ER-070-KAE-01 – Die Datei mit den gemerkten Käufern.</summary>
public sealed class RememberedBuyerStoreTests : IDisposable
{
    private static readonly RememberedBuyer Muster = new()
    {
        Name = "Muster & Söhne GmbH",
        PostalCode = "18055",
        City = "Rostock",
        Country = "DE",
        VatId = "DE123456789",
        Email = "rechnung@muster.example",
        SupplierNumber = "L-4711",
        LeitwegId = "04011000-1234512345-06",
    };

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "einvoice-buyers-" + Guid.NewGuid().ToString("N"));

    private readonly FakeProtection _protection = new();
    private readonly JsonSettingsStore _store;

    public RememberedBuyerStoreTests()
    {
        Directory.CreateDirectory(_directory);
        _store = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, _directory, _protection);
    }

    private string FilePath => Path.Combine(_directory, "kaeufer.json");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>
    /// Der Inhalt wird vollständig verglichen. Käme je ein Feld dazu, etwa eine
    /// Rechnungsnummer, fiele es hier auf.
    /// </summary>
    [Fact]
    public async Task GespeichertWerdenNurDieVereinbartenAngaben()
    {
        await _store.SaveBuyersAsync([Muster], Token);

        const string expected = """
            [
              {
                "Name": "Muster & Söhne GmbH",
                "PostalCode": "18055",
                "City": "Rostock",
                "Country": "DE",
                "VatId": "DE123456789",
                "Email": "rechnung@muster.example",
                "SupplierNumber": "L-4711",
                "LeitwegId": "04011000-1234512345-06"
              }
            ]
            """;

        Assert.Equal(expected.ReplaceLineEndings("\n"), (await ReadProtectedAsync()).ReplaceLineEndings("\n"));
        Assert.Equal([Muster], await _store.LoadBuyersAsync(Token));
    }

    /// <summary>In der Datei steht nichts Lesbares, auch nicht die Anzahl.</summary>
    [Fact]
    public async Task DieDateiEnthältNurEinenGeschütztenWert()
    {
        await _store.SaveBuyersAsync([Muster, Muster with { Name = "Zweite Firma" }], Token);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FilePath, Token));
        JsonProperty only = Assert.Single(document.RootElement.EnumerateObject());

        Assert.StartsWith("dpapi:", only.Value.GetString(), StringComparison.Ordinal);
        Assert.Equal(["kaeufer.json"], Directory.GetFiles(_directory).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData("{ BESCHÄDIGT")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"Protected":"dpapi:kein Base64"}""")]
    [InlineData("""{"Protected":"dpapi:AAAA"}""")]
    [InlineData("""{"Protected":"[{\"Name\":\"Klartext\",\"PostalCode\":\"1\",\"Country\":\"DE\"}]"}""")]
    public async Task BeschädigteDateiVerhindertNichts(string content)
    {
        await File.WriteAllTextAsync(FilePath, content, Token);

        Assert.Empty(await _store.LoadBuyersAsync(Token));

        await _store.SaveBuyersAsync([Muster], Token);

        Assert.Single(await _store.LoadBuyersAsync(Token));
    }

    [Fact]
    public async Task DateiEinesAnderenKontosHeißtKeineKäufer()
    {
        await _store.SaveBuyersAsync([Muster], Token);
        _protection.IsForeign = true;

        Assert.Empty(await _store.LoadBuyersAsync(Token));
    }

    [Fact]
    public async Task OhneSchutzEntstehtKeineDatei()
    {
        _protection.IsAvailable = false;

        await Assert.ThrowsAsync<IOException>(() => _store.SaveBuyersAsync([Muster], Token));
        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task LetzterKäuferGelöschtHeißtDateiGelöscht()
    {
        await _store.SaveBuyersAsync([], Token);
        await _store.SaveBuyersAsync([Muster], Token);
        await _store.SaveBuyersAsync([], Token);

        Assert.Empty(Directory.GetFiles(_directory));
    }

    /// <summary>Firmenvorlage und Tabellenaufbauten bleiben unberührt.</summary>
    [Fact]
    public async Task AndereDateienBleibenUnberührt()
    {
        await _store.SaveTemplateAsync(new CompanyTemplate { SellerName = "Eigene Firma", BankIban = "DE1" }, Token);
        string before = await File.ReadAllTextAsync(Path.Combine(_directory, "firmenvorlage.json"), Token);
        await _store.SaveBuyersAsync([Muster], Token);
        await _store.SaveBuyersAsync([], Token);

        Assert.Equal(before, await File.ReadAllTextAsync(Path.Combine(_directory, "firmenvorlage.json"), Token));
        Assert.Equal("DE1", (await _store.LoadTemplateAsync(Token)).BankIban);
    }

    [Fact]
    public void UnbrauchbareEinträgeZählenNicht()
    {
        IReadOnlyList<RememberedBuyer> usable = RememberedBuyers.Usable(
        [
            null,
            Muster with { Name = " " },
            Muster with { PostalCode = string.Empty },
            new RememberedBuyer { Name = "Ohne Angaben", PostalCode = "1", City = "Ort" },
            Muster with { Country = "XX", LeitwegId = "Bestellung 77" },
        ]);

        Assert.Equal([Muster with { Country = null, LeitwegId = null }], usable);
    }

    [Fact]
    public void LöschenEntferntGenauDiesenKäufer()
    {
        RememberedBuyer other = Muster with { PostalCode = "20095" };

        Assert.Equal([other], RememberedBuyers.Remove([Muster, other], Muster));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private async Task<string> ReadProtectedAsync()
    {
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FilePath, Token));
        string value = document.RootElement.GetProperty("Protected").GetString()!;

        return Encoding.UTF8.GetString(_protection.Protect(Convert.FromBase64String(value["dpapi:".Length..])));
    }
}
