using System.Globalization;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-035-DET-01 – Rabatt und Versandkosten auf die ganze Rechnung.
///
/// Zwei Positionen über zusammen 200,00. Übernommen wird nur, was mit
/// Nettosumme, Steuer und Gesamtbetrag auf den Cent aufgeht.
/// </summary>
public sealed class DocumentAllowanceDetectionTests : LayoutDetection
{
    private static readonly (string, string)[] TotalsWithDiscount =
        [("Nettobetrag", "190,00 EUR"), ("Umsatzsteuer 19 %", "36,10 EUR"), ("Gesamtbetrag", "226,10 EUR")];

    private static readonly (string, string)[] TotalsWithShipping =
        [("Nettobetrag", "205,90 EUR"), ("Umsatzsteuer 19 %", "39,12 EUR"), ("Gesamtbetrag", "245,02 EUR")];

    [Theory]
    [InlineData("Rabatt", "10,00 EUR", "Rabatt")]
    [InlineData("Rabatt", "-10,00 EUR", "Rabatt")]
    [InlineData("Rabatt:", "- 10,00 €", "Rabatt")]
    [InlineData("Rabatt", "10,00-", "Rabatt")]
    [InlineData("Rabatt 5 %", "-10,00 EUR", "Rabatt 5 %")]
    [InlineData("abzgl. 5 % Rabatt", "10,00 EUR", "5 % Rabatt")]
    [InlineData("abzüglich 5,00 % Treuerabatt", "10,00 EUR", "5,00 % Treuerabatt")]
    [InlineData("./. Nachlass", "10,00 EUR", "Nachlass")]
    [InlineData("- Preisnachlass", "10,00 EUR", "Preisnachlass")]
    [InlineData("5 % Rabatt auf 200,00 EUR", "10,00 EUR", "5 % Rabatt auf 200,00 EUR")]
    public async Task RabattWirdMitGrundÜbernommen(string label, string amount, string reason)
    {
        InvoiceDetectionResult result = await DetectWith([(label, amount), .. TotalsWithDiscount]);

        Assert.Equal(2, result.Lines.Count);
        DetectedAllowanceCharge item = Assert.Single(result.AllowancesAndCharges);
        Assert.Equal((false, 10.00m, reason), (item.IsCharge, item.Amount, item.Reason));
        Assert.Equal((VatCategory.StandardRate, 19m), (item.VatCategory, item.VatRate));
    }

    [Theory]
    [InlineData("Versand", "Versand")]
    [InlineData("Versandkosten:", "Versandkosten")]
    [InlineData("zzgl. Versandkostenpauschale", "Versandkostenpauschale")]
    [InlineData("zuzüglich Porto", "Porto")]
    [InlineData("+ Fracht", "Fracht")]
    [InlineData("Frachtkosten", "Frachtkosten")]
    [InlineData("Porto und Verpackung", "Porto und Verpackung")]
    [InlineData("Verpackung & Versand (DHL)", "Verpackung & Versand (DHL)")]
    public async Task VersandWirdMitGrundÜbernommen(string label, string reason)
    {
        InvoiceDetectionResult result = await DetectWith([(label, "5,90 EUR"), .. TotalsWithShipping]);

        Assert.Equal(2, result.Lines.Count);
        DetectedAllowanceCharge item = Assert.Single(result.AllowancesAndCharges);
        Assert.Equal((true, 5.90m, reason), (item.IsCharge, item.Amount, item.Reason));
    }

    /// <summary>
    /// Die Zwischensumme steht vor dem Rabatt. Als Nettosumme gelesen, nähme
    /// sie dem Rabatt den Platz.
    /// </summary>
    [Theory]
    [InlineData("Zwischensumme")]
    [InlineData("Summe")]
    [InlineData("Nettosumme")]
    [InlineData("Warenwert")]
    [InlineData("Gesamtsumme netto")]
    public async Task EineZwischensummeDavorIstNichtDieNettosumme(string label)
    {
        InvoiceDetectionResult result = await DetectWith(
            [(label, "200,00 EUR"), ("Rabatt", "-10,00 EUR"), .. TotalsWithDiscount]);

        Assert.Equal(2, result.Lines.Count);
        Assert.Equal(10.00m, Assert.Single(result.AllowancesAndCharges).Amount);
        Assert.Equal(190.00m, result.Totals.Net?.Value);
    }

    [Fact]
    public async Task RabattVersandUndMehrereZwischensummenGehenZusammenAuf()
    {
        InvoiceDetectionResult result = await DetectWith(
        [
            ("Zwischensumme", "200,00 EUR"), ("5 % Rabatt", "-10,00 EUR"), ("Zwischensumme", "190,00 EUR"),
            ("Versandkosten", "5,90 EUR"),
            ("Nettobetrag", "195,90 EUR"), ("Umsatzsteuer 19 %", "37,22 EUR"), ("Gesamtbetrag", "233,12 EUR"),
        ]);

        Assert.Equal([10.00m, 5.90m], result.AllowancesAndCharges.Select(item => item.Amount));
        Assert.Equal([false, true], result.AllowancesAndCharges.Select(item => item.IsCharge));
        Assert.Equal(195.90m, result.Totals.Net?.Value);
    }

    /// <summary>Ein zweiter Prozentsatz darf sich auf den schon verminderten Betrag beziehen.</summary>
    [Fact]
    public async Task EinZweiterRabattDarfAufDemErstenAufbauen()
    {
        InvoiceDetectionResult result = await DetectWith(
        [
            ("5 % Mengenrabatt", "-10,00 EUR"), ("10 % Treuerabatt", "-19,00 EUR"),
            ("Nettobetrag", "171,00 EUR"), ("Umsatzsteuer 19 %", "32,49 EUR"), ("Gesamtbetrag", "203,49 EUR"),
        ]);

        Assert.Equal([10.00m, 19.00m], result.AllowancesAndCharges.Select(item => item.Amount));
    }

    /// <summary>Manche Programme drucken nach dem Versand gleich die Steuer.</summary>
    [Fact]
    public async Task OhneNettosummeGenügenSteuerUndGesamtbetrag()
    {
        InvoiceDetectionResult result = await DetectWith(
            [("Zwischensumme", "200,00 EUR"), ("Versand", "5,90 EUR"), .. TotalsWithShipping[1..]]);

        Assert.Equal(5.90m, Assert.Single(result.AllowancesAndCharges).Amount);
        Assert.Equal(2, result.Lines.Count);
        Assert.Null(result.Totals.Net);
    }

    [Fact]
    public async Task KostenloserVersandWirdNichtEingetragen()
    {
        InvoiceDetectionResult result = await DetectWith(
            [("Rabatt", "-10,00 EUR"), ("Versandkosten", "0,00 EUR"), .. TotalsWithDiscount]);

        Assert.False(Assert.Single(result.AllowancesAndCharges).IsCharge);
    }

    /// <summary>„Versandkosten 0,00“ allein darf die Positionen nicht kosten.</summary>
    [Fact]
    public async Task NurKostenloserVersandLässtDiePositionenStehen()
    {
        InvoiceDetectionResult result = await DetectWith(
        [
            ("Versandkosten", "0,00 EUR"),
            ("Gesamt Netto", "200,00 EUR"), ("Umsatzsteuer 19 %", "38,00 EUR"), ("Gesamtbetrag", "238,00 EUR"),
        ]);

        Assert.Equal(2, result.Lines.Count);
        Assert.Empty(result.AllowancesAndCharges);
    }

    /// <summary>Die Zwischensumme der letzten Gruppe ist nicht die Summe aller Positionen.</summary>
    [Fact]
    public async Task GruppenUndRabattSchließenSichNichtAus()
    {
        InvoiceDetectionResult result = await DetectTable(
            Columns(null),
            [
                ["", "Arbeit", "", "", ""], ["1", "Beratung", "1", "140,00", "140,00"],
                ["", "Summe Arbeit", "", "", "140,00"],
                ["", "Material", "", "", ""], ["2", "Unterlagen", "3", "20,00", "60,00"],
                ["", "Summe Material", "", "", "60,00"],
            ],
            [("5 % Rabatt", "-10,00 EUR"), .. TotalsWithDiscount]);

        Assert.Equal(2, result.Lines.Count);
        Assert.Equal(10.00m, Assert.Single(result.AllowancesAndCharges).Amount);
    }

    [Theory]
    [InlineData("Rabatt", "10,01 EUR")]
    [InlineData("4 % Rabatt", "10,00 EUR")]
    [InlineData("5 % Rabatt 3 %", "10,00 EUR")]
    [InlineData("5 % Rabatt auf 150,00 EUR", "10,00 EUR")]
    [InlineData("Skonto", "10,00 EUR")]
    [InlineData("Rabatt bei Zahlung innerhalb von 10 Tagen", "10,00 EUR")]
    [InlineData("Rabatt (Skonto)", "10,00 EUR")]
    [InlineData("abzüglich Anzahlung", "10,00 EUR")]
    [InlineData("Rabatt auf Ihre Anzahlung", "10,00 EUR")]
    [InlineData("Sie sparen durch Rabatt", "10,00 EUR")]
    [InlineData("Rabatt brutto", "10,00 EUR")]
    [InlineData("Rabatt inkl. MwSt", "10,00 EUR")]
    [InlineData("zzgl. Rabatt", "10,00 EUR")]
    [InlineData("abzgl. Versandkosten", "10,00 EUR")]
    [InlineData("Versandkosten", "-10,00 EUR")]
    [InlineData("Gutschein", "10,00 EUR")]
    [InlineData("Rabatt", "10,00 $")]
    public async Task EinUnklarerAbzugVerwirftAlles(string label, string amount)
        => AssertNothing(await DetectWith([(label, amount), .. TotalsWithDiscount]));

    [Theory]
    [InlineData("inkl. Versand")]
    [InlineData("versandkostenfrei statt")]
    [InlineData("Versand enthalten")]
    [InlineData("Versand frei ab")]
    [InlineData("Mindermengenzuschlag")]
    public async Task EinUnklarerZuschlagVerwirftAlles(string label)
        => AssertNothing(await DetectWith([(label, "5,90 EUR"), .. TotalsWithShipping]));

    /// <summary>
    /// Bloße Hinweise ändern die Summe nicht. Die Rechnung wird erkannt wie
    /// bisher.
    /// </summary>
    [Theory]
    [InlineData("inkl. Versand")]
    [InlineData("Versandkosten")]
    [InlineData("Rabatt")]
    public async Task EinHinweisOhneWirkungAufDieSummeWirdNichtEingetragen(string label)
    {
        InvoiceDetectionResult result = await DetectWith(
        [
            ("Gesamt Netto", "200,00 EUR"), (label, "5,90 EUR"),
            ("Umsatzsteuer 19 %", "38,00 EUR"), ("Gesamtbetrag", "238,00 EUR"),
        ]);

        Assert.Equal(2, result.Lines.Count);
        Assert.Empty(result.AllowancesAndCharges);
    }

    [Fact]
    public async Task EinFremderBetragDazwischenVerwirftAlles()
        => AssertNothing(await DetectWith(
            [("Pfand", "3,00 EUR"), ("Rabatt", "-10,00 EUR"), .. TotalsWithDiscount]));

    [Fact]
    public async Task EineFalscheZwischensummeVerwirftAlles()
        => AssertNothing(await DetectWith(
            [("Zwischensumme", "201,00 EUR"), ("Rabatt", "-10,00 EUR"), .. TotalsWithDiscount]));

    [Theory]
    [InlineData("Umsatzsteuer 19 %", "36,11 EUR", "226,10 EUR")]
    [InlineData("Umsatzsteuer 19 %", "36,10 EUR", "226,11 EUR")]
    public async Task SteuerUndGesamtbetragMüssenPassen(string label, string tax, string gross)
        => AssertNothing(await DetectWith(
            [("Rabatt", "-10,00 EUR"), ("Nettobetrag", "190,00 EUR"), (label, tax), ("Gesamtbetrag", gross)]));

    /// <summary>Ein Abzug nach der Steuer mindert den Zahlbetrag, nicht den Nettobetrag.</summary>
    [Fact]
    public async Task EinAbzugNachDerSteuerIstKeinRabatt()
        => AssertNothing(await DetectWith(
        [
            ("Gesamt Netto", "200,00 EUR"), ("Umsatzsteuer 19 %", "38,00 EUR"), ("Gesamtbetrag", "238,00 EUR"),
            ("Rabatt", "-10,00 EUR"), ("Zahlbetrag", "228,00 EUR"),
        ]));

    /// <summary>
    /// Ohne Steuer trennt nur die Reihenfolge: Was unter dem Rechnungsbetrag
    /// abgezogen wird, gehört nicht mehr zu ihm.
    /// </summary>
    [Fact]
    public async Task EinAbzugNachDemRechnungsbetragIstKeinRabatt()
        => AssertNothing(await DetectTable(
            Columns(null), Rows(null, null),
            [("Rechnungsbetrag", "200,00 EUR"), ("Rabatt", "-10,00 EUR"), ("Zahlbetrag", "190,00 EUR")],
            ["Gemäß § 19 UStG wird keine Umsatzsteuer berechnet."]));

    /// <summary>
    /// Nur die Zwischensumme ist lesbar. Die Positionen allein zu übernehmen
    /// hieße, den Rabatt stillschweigend wegzulassen.
    /// </summary>
    [Fact]
    public async Task EinRabattOhneLesbareEndsummeVerwirftAlles()
        => AssertNothing(await DetectTable(
            Columns("USt"), Rows("19 %", "19 %"),
            [("Zwischensumme", "200,00 EUR"), ("Rabatt", "-10,00 EUR"), ("Endpreis", "190,00 EUR")]));

    /// <summary>
    /// Auf 7 und 19 Prozent lässt sich ein Rabatt nicht sicher verteilen. Hier
    /// ginge er bei 19 Prozent sogar auf; das kann Zufall sein.
    /// </summary>
    [Fact]
    public async Task VerschiedeneSteuersätzeVerwerfenAlles()
        => AssertNothing(await DetectTable(
            Columns("USt"), Rows("19 %", "7 %"),
            [
                ("Rabatt", "-10,00 EUR"), ("Nettobetrag", "190,00 EUR"),
                ("Umsatzsteuer", "28,90 EUR"), ("Gesamtbetrag", "218,90 EUR"),
            ]));

    [Fact]
    public async Task EineSteuerspalteLiefertDenSatz()
    {
        InvoiceDetectionResult result = await DetectTable(
            Columns("USt"), Rows("19 %", "19 %"), [("Rabatt", "-10,00 EUR"), .. TotalsWithDiscount]);

        Assert.Equal(19m, Assert.Single(result.AllowancesAndCharges).VatRate);
    }

    [Fact]
    public async Task KleinunternehmerRabattBleibtSteuerfrei()
    {
        InvoiceDetectionResult result = await DetectTable(
            Columns(null), Rows(null, null),
            [("Summe", "200,00 EUR"), ("Rabatt", "-10,00 EUR"), ("Rechnungsbetrag", "190,00 EUR")],
            ["Gemäß § 19 UStG wird keine Umsatzsteuer berechnet."]);

        DetectedAllowanceCharge item = Assert.Single(result.AllowancesAndCharges);
        Assert.Equal((VatCategory.Exempt, 0m), (item.VatCategory, item.VatRate));
        Assert.Equal(2, result.Lines.Count);
    }

    [Fact]
    public async Task ErkannteAngabenStehenImEntwurfUndInDenMeldungen()
    {
        InvoiceDetectionResult result = await DetectWith(
            [("5 % Rabatt", "-10,00 EUR"), .. TotalsWithDiscount]);
        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, result);

        AllowanceChargeDraft item = Assert.Single(draft.AllowancesAndCharges);
        Assert.Equal(("10,00", "5 % Rabatt", "19"), (item.Amount, item.Reason, item.VatRate));

        foreach (InvoiceLineDraft line in draft.Lines)
        {
            line.Unit = "C62";
        }

        Assert.Equal(226.10m, draft.TryCalculateTotals()?.GrandTotal);
        Assert.Contains(
            "1 Rabatt oder Zuschlag auf die ganze Rechnung wurde übernommen.",
            PrefillNotice.Describe(summary), StringComparison.Ordinal);
        Assert.Contains(
            DetectionOverview.Describe(result),
            // Die Übersicht folgt der Ländereinstellung, auf dem CI-Rechner also nicht der deutschen.
            entry => entry.Text.StartsWith(
                "Rabatt auf die ganze Rechnung erkannt: " + 10m.ToString("N2", CultureInfo.CurrentCulture),
                StringComparison.Ordinal));
    }

    [Fact]
    public async Task VonHandEingetrageneAngabenBleibenStehen()
    {
        InvoiceDetectionResult result = await DetectWith([("Rabatt", "-10,00 EUR"), .. TotalsWithDiscount]);
        var draft = new InvoiceDraft();
        AllowanceChargeDraft own = draft.AddAllowanceCharge(isCharge: true);

        PrefillSummary summary = DraftPrefiller.Apply(draft, result);

        Assert.Same(own, Assert.Single(draft.AllowancesAndCharges));
        Assert.Contains(
            "1 erkannter Rabatt oder Zuschlag wurde nicht übernommen, weil bereits einer erfasst ist.",
            PrefillNotice.Describe(summary), StringComparison.Ordinal);
    }

    private static void AssertNothing(InvoiceDetectionResult result)
    {
        Assert.Empty(result.Lines);
        Assert.Empty(result.AllowancesAndCharges);
    }

    private Task<InvoiceDetectionResult> DetectWith(IReadOnlyList<(string Label, string Amount)> totals)
        => DetectTable(Columns(null), Rows(null, null), totals);

    private static TableColumn[] Columns(string? vat)
        =>
        [
            TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75),
            TableColumn.Text("Menge", 230), TableColumn.Money("Einzelpreis", 290, 340),
            .. vat is null ? Array.Empty<TableColumn>() : [TableColumn.Text(vat, 390)],
            TableColumn.Money("Gesamtpreis", 480, 535),
        ];

    private static string[][] Rows(string? first, string? second)
        =>
        [
            ["1", "Beratung", "1", "140,00", .. first is null ? Array.Empty<string>() : [first], "140,00"],
            ["2", "Unterlagen", "3", "20,00", .. second is null ? Array.Empty<string>() : [second], "60,00"],
        ];
}
