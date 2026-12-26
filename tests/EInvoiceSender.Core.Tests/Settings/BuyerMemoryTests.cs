using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Settings;

/// <summary>ER-070-KAE-01 – Ausfüllen, Zurücknehmen und Merken der Angaben zum Käufer.</summary>
public sealed class BuyerMemoryTests : IDisposable
{
    private const string LeitwegIdOfMuster = "04011000-1234512345-06";

    private static readonly RememberedBuyer Muster = new()
    {
        Name = "Muster Technik GmbH",
        PostalCode = "18055",
        City = "Rostock",
        Country = "DE",
        VatId = "DE123456789",
        Email = "rechnung@muster.example",
        SupplierNumber = "L-4711",
        LeitwegId = LeitwegIdOfMuster,
    };

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "einvoice-buyer-" + Guid.NewGuid().ToString("N"));

    private readonly FakeProtection _protection = new();
    private readonly JsonSettingsStore _store;
    private readonly InvoiceDraft _draft = new();
    private readonly BuyerMemory _memory;

    public BuyerMemoryTests()
    {
        Directory.CreateDirectory(_directory);
        _store = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, _directory, _protection);
        _memory = new BuyerMemory(_draft, _store);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // ------------------------------------------------------------ Ausfüllen

    [Fact]
    public async Task BekannterKäuferFülltDieLeerenFelder()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);

        Assert.Equal(("DE", "DE123456789", "rechnung@muster.example", "L-4711", LeitwegIdOfMuster), Filled());
        Assert.Equal(FieldOrigin.Remembered, _draft.OriginOf(nameof(_draft.SellerIdentifier)));
        Assert.True(_memory.IsRequested);
        Assert.False(_memory.HasDifferences);
    }

    /// <summary>Straße und Ort werden nicht eingetragen; sie stehen in der PDF.</summary>
    [Fact]
    public async Task AnschriftWirdNichtAusgefüllt()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);

        Assert.Empty(_draft.BuyerCity);
        Assert.Empty(_draft.BuyerStreet);
    }

    [Theory]
    [InlineData("MUSTER  Technik gmbh ", " 18055", true)]
    [InlineData("Muster Technik", "18055", false)]
    [InlineData("Muster-Technik GmbH", "18055", false)]
    [InlineData("Muster Technik GmbH", "18057", false)]
    [InlineData("Muster Technik GmbH", "", false)]
    [InlineData("", "18055", false)]
    public async Task WiedererkanntWirdNurGenau(string name, string postalCode, bool isKnown)
    {
        await StartAsync(name, postalCode, Muster);

        Assert.Equal(isKnown ? "L-4711" : string.Empty, _draft.SellerIdentifier);
        Assert.Equal(isKnown, _memory.IsRequested);
    }

    [Fact]
    public async Task VonHandEingetippterKäuferWirdAuchErkannt()
    {
        await StartAsync("Muster Technik GmbH", string.Empty, Muster);
        _draft.BuyerPostalCode = "18055";

        Assert.Equal("L-4711", _draft.SellerIdentifier);
        Assert.Equal(FieldOrigin.Manual, _draft.OriginOf(nameof(_draft.BuyerPostalCode)));
    }

    // -------------------------------------------------------- PDF hat Vorrang

    [Fact]
    public async Task GelesenesBleibtUndDerUnterschiedWirdGenannt()
    {
        await _store.SaveBuyersAsync([Muster], Token);
        Detect("Muster Technik GmbH", "18055", vatId: "DE999999999", email: "RECHNUNG@muster.example");
        await _memory.LoadAsync(Token);

        Assert.Equal("DE999999999", _draft.BuyerVatId);
        Assert.Contains("USt-IdNr. DE123456789", _memory.Differences, StringComparison.Ordinal);
        Assert.DoesNotContain("E-Mail", _memory.Differences, StringComparison.Ordinal);

        _draft.BuyerVatId = "DE123456789";

        Assert.False(_memory.HasDifferences);
    }

    /// <summary>Wer ein gemerktes Feld leert, bekommt es nicht wieder gefüllt.</summary>
    [Fact]
    public async Task EigeneÄnderungBleibt()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);
        _draft.BuyerEmail = string.Empty;
        _draft.BuyerVatId = "DE111111111";
        await _memory.LoadAsync(Token);

        Assert.Empty(_draft.BuyerEmail);
        Assert.Equal("DE111111111", _draft.BuyerVatId);
        Assert.False(_memory.HasDifferences);
    }

    [Fact]
    public async Task VorhandenerWertWirdNieErsetztEgalWoherErKommt()
    {
        _draft.Prefill(draft => draft.BuyerCountry = "AT");
        await StartAsync("Muster Technik GmbH", "18055", Muster);

        Assert.Equal("AT", _draft.BuyerCountry);
        Assert.Equal("L-4711", _draft.SellerIdentifier);
    }

    // ---------------------------------------------------------- Zurücknehmen

    [Theory]
    [InlineData("Andere Firma GmbH", "18055")]
    [InlineData("Muster Technik GmbH", "20095")]
    public async Task AndererKäuferNimmtAllesGemerkteZurück(string name, string postalCode)
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);
        _draft.BuyerName = name;
        _draft.BuyerPostalCode = postalCode;

        Assert.Equal((string.Empty, string.Empty, string.Empty, string.Empty, string.Empty), Filled());
        Assert.Equal(FieldOrigin.Default, _draft.OriginOf(nameof(_draft.SellerIdentifier)));
        Assert.False(_memory.IsRequested);
    }

    [Fact]
    public async Task SelbstGeändertesUndGelesenesBleibtBeimAnderenKäufer()
    {
        await _store.SaveBuyersAsync([Muster], Token);
        Detect("Muster Technik GmbH", "18055", vatId: "DE999999999", email: null);
        await _memory.LoadAsync(Token);
        _draft.BuyerEmail = "neu@andere.example";
        _draft.BuyerName = "Andere Firma GmbH";

        Assert.Equal(
            (string.Empty, "DE999999999", "neu@andere.example", string.Empty, string.Empty), Filled());
    }

    [Fact]
    public async Task WechselZwischenZweiGemerktenKäufernMischtNichts()
    {
        var other = new RememberedBuyer { Name = "Andere Firma GmbH", PostalCode = "18055", Country = "AT" };
        await StartAsync("Muster Technik GmbH", "18055", Muster, other);
        _draft.BuyerName = "Andere Firma GmbH";

        Assert.Equal(("AT", string.Empty, string.Empty, string.Empty, string.Empty), Filled());
        Assert.True(_memory.IsRequested);

        _draft.BuyerName = "Dritte Firma GmbH";

        Assert.Empty(_draft.BuyerCountry);
        Assert.False(_memory.IsRequested);
    }

    /// <summary>Nach dem Löschen in den Einstellungen füllt der Käufer auch die laufende Rechnung nicht mehr.</summary>
    [Fact]
    public async Task GelöschterKäuferVerschwindetAusDemFormular()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);
        await _store.SaveBuyersAsync([], Token);
        await _memory.LoadAsync(Token);

        Assert.Empty(_draft.SellerIdentifier);
        Assert.False(_memory.IsRequested);
    }

    // ---------------------------------------------------------------- Merken

    [Fact]
    public async Task OhneAnkreuzenWirdNichtsGemerkt()
    {
        await StartAsync("Muster Technik GmbH", "18055");
        _draft.SellerIdentifier = "L-4711";

        Assert.False(_memory.IsRequested);
        Assert.Empty(await _memory.SaveAsync(Token));
        Assert.Empty(Directory.GetFiles(_directory));
    }

    /// <summary>Das Häkchen gilt dem Käufer im Formular, auch wenn sein Name noch berichtigt wird.</summary>
    [Fact]
    public async Task AngekreuztWirdGemerktWasAufDerRechnungSteht()
    {
        await StartAsync("Muster Technk GmbH", "18055");
        _memory.IsRequested = true;
        _draft.BuyerName = "Muster Technik GmbH";
        _draft.BuyerCity = "Rostock";
        _draft.BuyerCountry = "DE";
        _draft.BuyerVatId = "DE123456789";
        _draft.BuyerEmail = "rechnung@muster.example";
        _draft.SellerIdentifier = "L-4711";
        _draft.BuyerReference = LeitwegIdOfMuster;

        Assert.Empty(await _memory.SaveAsync(Token));
        Assert.Equal([Muster], await _store.LoadBuyersAsync(Token));
    }

    [Fact]
    public async Task GeänderteUndGeleerteAngabeGiltBeimNächstenMal()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);
        _draft.BuyerCity = "Rostock";
        _draft.SellerIdentifier = "L-0815";
        _draft.BuyerEmail = string.Empty;
        await _memory.SaveAsync(Token);

        Assert.Equal(
            [Muster with { SupplierNumber = "L-0815", Email = null }], await _store.LoadBuyersAsync(Token));
    }

    [Fact]
    public async Task OhneHäkchenBleibtDerGemerkteStand()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);
        _memory.IsRequested = false;
        _draft.SellerIdentifier = "L-0815";
        await _memory.SaveAsync(Token);
        await _memory.LoadAsync(Token);

        Assert.False(_memory.IsRequested);
        Assert.Equal([Muster], await _store.LoadBuyersAsync(Token));
    }

    /// <summary>Eine Bestellnummer gehört zur einzelnen Rechnung und verdrängt nichts.</summary>
    [Fact]
    public async Task BestellnummerWirdNichtGemerktUndErsetztKeineLeitwegId()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);
        _draft.BuyerCity = "Rostock";
        _draft.BuyerReference = "Bestellung 77";
        await _memory.SaveAsync(Token);

        Assert.Equal([Muster], await _store.LoadBuyersAsync(Token));
    }

    [Fact]
    public async Task NächsteRechnungBeginntOhneHäkchenUndAngaben()
    {
        await StartAsync("Muster Technik GmbH", "18055", Muster);
        _draft.Reset();
        _memory.Reset();

        Assert.False(_memory.IsRequested);
        Assert.Empty(_draft.SellerIdentifier);

        _draft.BuyerName = "Muster Technik GmbH";
        _draft.BuyerPostalCode = "18055";

        Assert.Equal("L-4711", _draft.SellerIdentifier);
    }

    // ------------------------------------------------------- Wenn es nicht geht

    [Fact]
    public async Task OhneSchutzWirdNichtsGespeichertUndDerGrundGenannt()
    {
        _protection.IsAvailable = false;
        await StartAsync("Muster Technik GmbH", "18055");
        _draft.SellerIdentifier = "L-4711";
        _memory.IsRequested = true;
        await _memory.SaveAsync(Token);

        Assert.False(_memory.CanRemember);
        Assert.Contains("nichts geschützt speichern", _memory.Hint, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task OhnePostleitzahlLässtSichNichtsMerken()
    {
        await StartAsync("Muster Technik GmbH", string.Empty);

        Assert.False(_memory.CanRemember);

        _draft.BuyerPostalCode = "18055";

        Assert.True(_memory.CanRemember);
    }

    [Fact]
    public async Task VolleListeVerdrängtNiemanden()
    {
        RememberedBuyer[] many =
        [
            Muster, .. Enumerable.Range(1, RememberedBuyers.MaximumCount - 1).Select(
                number => new RememberedBuyer { Name = $"Firma {number}", PostalCode = "10115", Country = "DE" }),
        ];
        await StartAsync("Neue Firma GmbH", "18055", many);

        Assert.False(_memory.CanRemember);
        Assert.Contains("200 Käufer", _memory.Hint, StringComparison.Ordinal);

        _draft.BuyerName = Muster.Name;
        _draft.SellerIdentifier = "L-0815";
        await _memory.SaveAsync(Token);

        IReadOnlyList<RememberedBuyer> saved = await _store.LoadBuyersAsync(Token);

        Assert.Equal(RememberedBuyers.MaximumCount, saved.Count);
        Assert.Equal("L-0815", RememberedBuyers.Find(saved, Muster.Name, Muster.PostalCode)?.SupplierNumber);
    }

    /// <summary>Ist die Datei gerade gesperrt, wird sie nicht mit nur einem Käufer überschrieben.</summary>
    [Fact]
    public async Task GesperrteDateiWirdNichtÜberschrieben()
    {
        await StartAsync("Neue Firma GmbH", "18055", Muster);
        _draft.SellerIdentifier = "L-1";
        _memory.IsRequested = true;

        await using (new FileStream(
            Path.Combine(_directory, "kaeufer.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Contains("nicht gemerkt werden", await _memory.SaveAsync(Token), StringComparison.Ordinal);
        }

        Assert.Equal([Muster], await _store.LoadBuyersAsync(Token));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private async Task StartAsync(string name, string postalCode, params RememberedBuyer[] remembered)
    {
        if (remembered.Length > 0)
        {
            await _store.SaveBuyersAsync(remembered, Token);
        }

        _draft.Prefill(draft =>
        {
            draft.BuyerName = name;
            draft.BuyerPostalCode = postalCode;
        });
        await _memory.LoadAsync(Token);
    }

    private void Detect(string name, string postalCode, string vatId, string? email)
        => DraftPrefiller.Apply(_draft, new InvoiceDetectionResult
        {
            HasUsableText = true,
            Buyer = new DetectedParty
            {
                Name = Reliable(name),
                PostalCode = Reliable(postalCode),
                VatId = Reliable(vatId),
                Email = email is null ? null : Reliable(email),
            },
        });

    private static DetectedValue<string> Reliable(string value)
        => new(value, DetectionConfidence.High, "Test");

    private (string Country, string VatId, string Email, string SupplierNumber, string Reference) Filled()
        => (_draft.BuyerCountry, _draft.BuyerVatId, _draft.BuyerEmail, _draft.SellerIdentifier, _draft.BuyerReference);
}
