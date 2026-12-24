using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// Prüft, welche Schreibweisen einer Mengeneinheit erkannt werden
/// (ER-032-DET-01).
///
/// **Der Fehler:** In einer eigenen Einheitenspalte wurde aus „m²“ und „m³“
/// still „Meter“, weil die Hochzahl als Sonderzeichen entfernt wurde. Die
/// Summen stimmten trotzdem, deshalb wies nichts darauf hin.
/// </summary>
public sealed class PositionUnitSpellingTests : IDisposable
{
    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    public static TheoryData<string, string> Spellings() => new()
    {
        { "Tag", "DAY" }, { "Tage", "DAY" },
        { "Woche", "WEE" }, { "Wochen", "WEE" },
        { "Monat", "MON" }, { "Monate", "MON" },
        { "Min.", "MIN" }, { "Minute", "MIN" }, { "Minuten", "MIN" },
        { "km", "KMT" }, { "Kilometer", "KMT" },
        { "m²", "MTK" }, { "m2", "MTK" }, { "qm", "MTK" },
        { "m³", "MTQ" }, { "m3", "MTQ" }, { "cbm", "MTQ" },
        { "l", "LTR" }, { "Liter", "LTR" },
        { "t", "TNE" }, { "Tonne", "TNE" }, { "Tonnen", "TNE" },
        { "psch.", "LS" }, { "pausch.", "LS" }, { "pauschal", "LS" }, { "Pauschale", "LS" },

        // Schon vorher erkannt; die strengere Prüfung darf sie nicht verlieren.
        { "Std.", "HUR" }, { "h", "HUR" }, { "Stk.", "C62" }, { "Stück", "C62" },
        { "kg", "KGM" }, { "m", "MTR" }, { "C62", "C62" },
    };

    [Theory]
    [MemberData(nameof(Spellings))]
    public async Task EineEindeutigeSchreibweiseWirdInBeidenAufbautenErkannt(string unit, string expected)
    {
        Assert.Equal(expected, Assert.Single(await Detect(OwnColumn(unit))).UnitCode);
        Assert.Equal(expected, Assert.Single(await Detect(BehindQuantity(unit))).UnitCode);
    }

    /// <summary>
    /// Was das Formular nicht zur Auswahl hat, zeigt es als leeres Feld. Der
    /// Anwender könnte die erkannte Einheit dann nicht prüfen.
    /// </summary>
    [Theory]
    [MemberData(nameof(Spellings))]
    public void JedeErkannteEinheitStehtImFormularZurAuswahl(string unit, string expected)
        => Assert.True(
            UnitCodeList.CommonUnits.Any(u => u.Code == expected),
            $"„{unit}“ ergibt {expected}, das Formular bietet den Code aber nicht an.");

    /// <summary>
    /// Ein Zeichen, das nicht verstanden wird, verwirft die ganze Tabelle. Es
    /// wegzulassen machte aus einer anderen Einheit eine bekannte.
    /// </summary>
    [Theory]
    [InlineData("Fass")]
    [InlineData("lfd. m")]
    [InlineData("m/h")]
    [InlineData("m²/Tag")]
    [InlineData("(m)")]
    [InlineData("m*")]
    [InlineData("m..")]
    [InlineData("k.g")]
    public async Task EineUnklareEinheitVerwirftDieTabelle(string unit)
    {
        Assert.Empty(await Detect(OwnColumn(unit)));
        Assert.Empty(await Detect(BehindQuantity(unit)));
    }

    [Fact]
    public async Task EineZuBreiteEinheitVerwirftDieTabelle()
        => Assert.Empty(await Detect(PositionTablePdf.Create(
            net: "200,00", tax: "38,00", gross: "238,00",
            rows: [new PositionTableRow("Beratung", "2", "Pauschale", "100,00", "200,00", "19 %")])));

    /// <summary>
    /// Textprogramme setzen die Hochzahl oft als eigene, angehobene „2“. Je
    /// nach Höhe liest die Textextraktion sie als Teil der Zeile oder als
    /// eigene Zeile. In keinem Fall darf „Meter“ übrig bleiben.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1.5)]
    [InlineData(3.5)]
    [InlineData(6)]
    public async Task EineAngehobeneZweiErgibtNieMeter(double raised)
    {
        const double FirstRowTop = 126;
        const double BehindM = 350 + 8.33;

        foreach (double rowTop in new[] { FirstRowTop, FirstRowTop + 18 })
        {
            IReadOnlyList<DetectedInvoiceLine> lines = await Detect(PositionTablePdf.Create(
                net: "400,00", tax: "76,00", gross: "476,00",
                additional: [new PositionedPdfText("2", BehindM, rowTop - raised)],
                rows:
                [
                    new PositionTableRow("Boden", "2", "m", "100,00", "200,00", "19 %"),
                    new PositionTableRow("Wand", "2", "m", "100,00", "200,00", "19 %"),
                ]));

            Assert.True(
                lines.Count == 0 || lines[rowTop > FirstRowTop ? 1 : 0].UnitCode == "MTK",
                $"Einheiten: {string.Join(", ", lines.Select(l => l.UnitCode))}");
        }
    }

    /// <summary>
    /// Eine Einheitenspalte, in die auch „Kilometer“ passt. Ragt ein Wort über
    /// die Spaltengrenze hinaus, wird die Tabelle verworfen; das prüft
    /// <see cref="EineZuBreiteEinheitVerwirftDieTabelle"/>.
    /// </summary>
    private static byte[] OwnColumn(string unit) => LayoutTablePdf.Create(
        [
            TableColumn.Text("Pos.", 30),
            TableColumn.Text("Beschreibung", 80),
            TableColumn.Text("Menge", 280),
            TableColumn.Text("Einheit", 330),
            TableColumn.Money("Einzelpreis", 420, 475),
            TableColumn.Money("Gesamt", 500, 548),
        ],
        [["1", "Beratung", "2", unit, "100,00", "200,00"]],
        net: "200,00", tax: "38,00", gross: "238,00");

    private static byte[] BehindQuantity(string unit) => LayoutTablePdf.Create(
        [
            TableColumn.Text("Pos.", 30),
            TableColumn.Text("Beschreibung", 80),
            TableColumn.Text("Menge", 300),
            TableColumn.Money("Einzelpreis", 410, 465),
            TableColumn.Money("Gesamt", 490, 548),
        ],
        [["1", "Beratung", $"2 {unit}", "100,00", "200,00"]],
        net: "200,00", tax: "38,00", gross: "238,00");

    private async Task<IReadOnlyList<DetectedInvoiceLine>> Detect(byte[] pdf)
    {
        string path = TestPdfFactory.WriteToTempFile(pdf);
        _temporaryFiles.Add(path);

        return (await _detector.DetectAsync(path, null, TestContext.Current.CancellationToken)).Lines;
    }

    public void Dispose()
    {
        foreach (string path in _temporaryFiles.Where(File.Exists))
        {
            File.Delete(path);
        }
    }
}
