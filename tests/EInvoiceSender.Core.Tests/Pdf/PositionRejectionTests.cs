using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-060-QUA-01 – Der genannte Grund, wenn eine Tabelle nicht übernommen wird.
///
/// Die Kennung steht in Meldungen von Anwendern, und ER-060-TAB-01 bietet das
/// Zuordnen nur bei <see cref="PositionRejection.NoHeader"/> an. „Keine
/// Positionen“ allein genügt deshalb nicht: Es muss auch der richtige Grund sein.
///
/// Ausgangspunkt ist immer dieselbe Rechnung: 200,00 und 60,00 mit 19 % Steuer.
/// </summary>
public sealed class PositionRejectionTests : LayoutDetection
{
    private static readonly double[] Lefts = [30, 80, 230, 300, 380, 470];

    private static readonly string[] Header = ["Pos.", "Bezeichnung", "Menge", "Einzelpreis", "Gesamtpreis", "MwSt"];
    private static readonly string[] First = ["1", "Beratung", "2", "100,00", "200,00", "19 %"];
    private static readonly string[] Second = ["2", "Unterlagen", "3", "20,00", "60,00", "19 %"];

    private static readonly string[][] Totals =
        [Sum("Gesamt Netto", "260,00"), Sum("Umsatzsteuer 19 %", "49,40"), Sum("Gesamtbetrag", "309,40")];

    [Fact]
    public Task VollständigeTabelleHatKeinenGrund()
        => AssertReason(PositionRejection.None, [Header, First, Second, .. Totals]);

    [Fact]
    public Task UnbekannteÜberschrift()
        => AssertReason(PositionRejection.NoHeader,
            [["Pos.", "Bezeichnung", "Kolli", "Einzelpreis", "Gesamtpreis", "MwSt"], First, Second, .. Totals]);

    /// <summary>
    /// Alle Überschriften sind bekannt, nur steht der Gesamtpreis vor dem
    /// Einzelpreis. Die Beträge gehen auf; der Aufbau ist trotzdem keiner,
    /// den die Erkennung kennt.
    /// </summary>
    [Fact]
    public Task GesamtpreisVorDemEinzelpreis()
        => AssertReason(PositionRejection.NoHeader,
        [
            ["Pos.", "Bezeichnung", "Menge", "Gesamtpreis", "Einzelpreis", "MwSt"],
            ["1", "Beratung", "2", "200,00", "100,00", "19 %"],
            ["2", "Unterlagen", "3", "60,00", "20,00", "19 %"],
            .. Totals,
        ]);

    [Fact]
    public Task ZweiterTabellenkopfAufDerselbenSeite()
        => AssertReason(PositionRejection.SeveralTables, [Header, First, Header, Second, .. Totals]);

    [Fact]
    public Task ZweiSteuersätzeOhneSteuerspalte()
        => AssertReason(PositionRejection.VatRateUnclear,
        [
            Header[..^1], First[..^1], Second[..^1],
            Sum("Gesamt Netto", "260,00"), Sum("Umsatzsteuer 7 %", "4,20"), Sum("Umsatzsteuer 19 %", "38,00"),
            Sum("Gesamtbetrag", "302,20"),
        ]);

    [Fact]
    public Task FalscherÜbertragUnterDenPositionen()
        => AssertReason(PositionRejection.CarryMismatch,
            [Header, First, Sum("Übertrag", "190,00")],
            [Header, Second, .. Totals]);

    [Fact]
    public Task FalscherÜbertragÜberDemWiederholtenKopf()
        => AssertReason(PositionRejection.CarryMismatch,
            [Header, First],
            [Sum("Übertrag", "190,00"), Header, Second, .. Totals]);

    [Fact]
    public Task DoppeltePositionsnummer()
        => AssertReason(PositionRejection.NumberingBroken,
            [Header, First, ["1", .. Second[1..]], .. Totals]);

    [Fact]
    public Task LückeInDenNummernNachDemSeitenwechsel()
        => AssertReason(PositionRejection.NumberingBroken,
            [Header, First],
            [Header, ["3", .. Second[1..]], .. Totals]);

    [Fact]
    public Task ZeilenbetragPasstNichtZuMengeUndPreis()
        => AssertReason(PositionRejection.LineNotUnderstood,
            [Header, First, ["2", "Unterlagen", "3", "20,00", "61,00", "19 %"], .. Totals]);

    /// <summary>
    /// Die unbekannte Einheit fällt schon in der Zeile auf und nicht erst,
    /// wenn die Summen verglichen werden.
    /// </summary>
    [Fact]
    public Task UnbekannteEinheitHinterDerMenge()
        => AssertReason(PositionRejection.LineNotUnderstood,
            [Header, ["1", "Beratung", "2 Fass", "100,00", "200,00", "19 %"], Second, .. Totals]);

    /// <summary>Ohne Gesamtspalte verrät nur die Zeile selbst, dass der Rabatt zu groß ist.</summary>
    [Fact]
    public Task RabattHöherAlsDerZeilenbetrag()
        => AssertReason(PositionRejection.LineNotUnderstood,
        [
            ["Pos.", "Bezeichnung", "Menge", "Einzelpreis", "Rabatt", "MwSt"],
            ["1", "Beratung", "2", "100,00", "250,00 €", "19 %"],
            ["2", "Unterlagen", "3", "20,00", "", "19 %"],
            .. Totals,
        ]);

    [Fact]
    public Task TabelleOhneSummen()
        => AssertReason(PositionRejection.EndNotFound, [Header, First, Second]);

    [Fact]
    public Task WeiterePositionUnterDenSummen()
        => AssertReason(PositionRejection.PositionsAfterEnd, [Header, First, .. Totals, Second]);

    [Fact]
    public Task WeiterePositionAufEinerSeiteOhneKopf()
        => AssertReason(PositionRejection.PositionsAfterEnd, [Header, First, .. Totals], [Second]);

    /// <summary>10 % von 260,00 wären 26,00 und nicht 10,00.</summary>
    [Fact]
    public Task RabattAufDieGanzeRechnungGehtNichtAuf()
        => AssertReason(PositionRejection.AllowanceMismatch,
        [
            Header, First, Second,
            Sum("Zwischensumme", "260,00"), Sum("10 % Rabatt", "10,00"),
            Sum("Nettobetrag", "250,00"), Sum("Umsatzsteuer 19 %", "47,50"), Sum("Gesamtbetrag", "297,50"),
        ]);

    [Fact]
    public Task RechnungssummePasstNichtZuDenPositionen()
        => AssertReason(PositionRejection.TotalsMismatch,
        [
            Header, First, Second,
            Sum("Gesamt Netto", "270,00"), Sum("Umsatzsteuer 19 %", "51,30"), Sum("Gesamtbetrag", "321,30"),
        ]);

    // --------------------------------------------------------- Hilfsmittel

    private async Task AssertReason(PositionRejection expected, params string[][][] pages)
    {
        InvoiceDetectionResult result = await Detect(
            TextPdfBuilder.CreatePositionedPages([.. pages.Select(Page)]));

        Assert.Equal(expected, result.PositionRejection);
        Assert.Equal(expected == PositionRejection.None ? 2 : 0, result.Lines.Count);
    }

    private static string[] Sum(string label, string amount) => ["", label, "", "", amount];

    /// <summary>Zellen stehen linksbündig unter ihrer Überschrift, Zeilen im Abstand von 18 Punkt.</summary>
    private static List<PositionedPdfText> Page(string[][] rows)
        =>
        [
            new("Rechnungsnummer: RE-2026-0601", 56, 32),
            .. rows.SelectMany((row, index) => row
                .Select((text, column) => new PositionedPdfText(text, Lefts[column], 120 + (index * 18)))
                .Where(cell => cell.Text.Length > 0)),
        ];
}
