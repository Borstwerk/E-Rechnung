using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-050-DET-01 – Anzahlungen zwischen Gesamtbetrag und Zahlbetrag.
///
/// Die Rechnung lautet über 1.000,00 netto und 1.190,00 brutto. Übernommen
/// wird nur, was auf den Cent zum Zahlbetrag führt.
/// </summary>
public sealed class PrepaymentDetectionTests : LayoutDetection
{
    private static readonly DateOnly PaidOn = new(2026, 11, 1);

    [Theory]
    [InlineData("abzüglich Anzahlung vom 01.11.2026 (RE-0250)", "-476,00 EUR")]
    [InlineData("abzgl. Anzahlungsrechnung RE-0250 vom 01.11.2026", "476,00 EUR")]
    [InlineData("1. Abschlagsrechnung RE-0250 vom 01.11.2026", "-476,00 EUR")]
    [InlineData("Abschlagszahlung RE-0250 01.11.2026", "476,00-")]
    [InlineData("./. Teilrechnung Nr. RE-0250 vom 01.11.2026", "476,00 €")]
    [InlineData("Vorauszahlung gemäß RE-0250 vom 2026-11-01", "- 476,00 €")]
    public async Task AnzahlungWirdMitNummerUndDatumÜbernommen(string label, string amount)
    {
        InvoiceDetectionResult result = await DetectWith([(label, amount), ("Zahlbetrag", "714,00 EUR")]);

        Assert.Single(result.Lines);
        DetectedPrepayment item = Assert.Single(result.Prepayments);
        Assert.Equal((476.00m, "RE-0250", PaidOn), (item.GrossAmount, item.InvoiceNumber, item.Date));
        Assert.Equal((400.00m, 76.00m, 19m, true), (item.NetAmount, item.TaxAmount, item.VatRate, item.IsCalculated));
        Assert.Equal((1190.00m, 714.00m), (result.Totals.Gross?.Value, result.Totals.Payable?.Value));

        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, result);
        PrepaymentDraft filled = Assert.Single(draft.Prepayments);

        Assert.Equal(
            ("RE-0250", PaidOn, "400,00", "19", "76,00", "476,00"),
            (filled.InvoiceNumber, filled.Date, filled.NetAmount, filled.VatRate, filled.TaxAmount, filled.GrossAmount));
        Assert.Equal(714.00m, Calculate(draft)?.DuePayableAmount);
        Assert.Contains("1 Anzahlung wurde übernommen.", PrefillNotice.Describe(summary), StringComparison.Ordinal);
        Assert.Contains("aus dem Bruttobetrag berechnet", PrefillNotice.Describe(summary), StringComparison.Ordinal);
        Assert.Contains(
            DetectionOverview.Describe(result),
            entry => entry is { Kind: DetectionEntryKind.Uncertain, Label: "Anzahlung" });
    }

    [Theory]
    [InlineData("Zahlbetrag")]
    [InlineData("Restbetrag")]
    [InlineData("Noch zu zahlen")]
    [InlineData("Verbleibender Betrag")]
    [InlineData("Offener Betrag")]
    [InlineData("Restforderung nach Abzug der Anzahlung")]
    [InlineData("Endbetrag")]
    public async Task BeschriftungenDesZahlbetrags(string label)
    {
        InvoiceDetectionResult result = await DetectWith(
            [("abzgl. Anzahlung RE-0250", "-476,00 EUR"), (label, "714,00 EUR")]);

        Assert.Single(result.Lines);
        Assert.Single(result.Prepayments);
        Assert.Equal((1190.00m, 714.00m), (result.Totals.Gross?.Value, result.Totals.Payable?.Value));
    }

    [Fact]
    public async Task MehrereAnzahlungenMitÜberschriftUndSumme()
    {
        InvoiceDetectionResult result = await DetectWith(
        [
            ("Abzüglich erhaltener Anzahlungen:", ""),
            ("RE-0250 vom 01.11.2026", "476,00 EUR"),
            ("RE-0260 vom 15.11.2026", "119,00 EUR"),
            ("Summe der Anzahlungen", "595,00 EUR"),
            ("Restbetrag", "595,00 EUR"),
        ]);

        Assert.Equal(["RE-0250", "RE-0260"], result.Prepayments.Select(item => item.InvoiceNumber));
        Assert.Equal([476.00m, 119.00m], result.Prepayments.Select(item => item.GrossAmount));
        Assert.Single(result.Lines);
    }

    /// <summary>Gedruckte Beträge gehen vor. Sie sind nicht berechnet und brauchen keinen Hinweis.</summary>
    [Fact]
    public async Task GedrucktesNettoUndSteuerWerdenÜbernommen()
    {
        InvoiceDetectionResult threeAmounts = await DetectWith(
            [("Anzahlung RE-0250 vom 01.11.2026 400,00 76,01", "476,01 EUR"), ("Zahlbetrag", "713,99 EUR")]);
        InvoiceDetectionResult ownLine = await DetectWith(
        [
            ("abzgl. Anzahlung RE-0250", "476,01 EUR"), ("darin enthaltene USt 19 %", "76,01 EUR"),
            ("Zahlbetrag", "713,99 EUR"),
        ]);
        InvoiceDetectionResult sameLine = await DetectWith(
            [("Anzahlung RE-0250 inkl. 19 % USt 76,01 EUR", "-476,01 EUR"), ("Zahlbetrag", "713,99 EUR")]);

        Assert.All([threeAmounts, ownLine, sameLine], result =>
        {
            DetectedPrepayment item = Assert.Single(result.Prepayments);
            Assert.Equal((400.00m, 76.01m, 19m, false), (item.NetAmount, item.TaxAmount, item.VatRate, item.IsCalculated));
            Assert.Equal(190.00m, result.Totals.Tax?.Value);

            PrepaymentDraft draft = Assert.Single(Prefilled(result).Prepayments);
            Assert.Equal(("400,00", "76,01", "476,01"), (draft.NetAmount, draft.TaxAmount, draft.GrossAmount));
        });
    }

    /// <summary>
    /// Bei zwei Steuersätzen ist offen, wie sich die Anzahlung aufteilt. Der
    /// Bruttobetrag bleibt sichtbar; mit dem Satz rechnet das Formular weiter.
    /// </summary>
    [Fact]
    public async Task BeiZweiSteuersätzenBleibenNettoUndSteuerOffen()
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            Intro,
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75), TableColumn.Text("Menge", 230),
                TableColumn.Money("Einzelpreis", 290, 340), TableColumn.Text("USt %", 390),
                TableColumn.Money("Gesamtpreis", 480, 535),
            ],
            [["1", "Montage", "1", "900,00", "19 %", "900,00"], ["2", "Pflanzen", "1", "100,00", "7 %", "100,00"]],
            [
                ("Gesamt Netto", "1.000,00 EUR"), ("Umsatzsteuer", "178,00 EUR"), ("Gesamtbetrag", "1.178,00 EUR"),
                ("abzgl. Anzahlung RE-0250", "-476,00 EUR"), ("Zahlbetrag", "702,00 EUR"),
            ],
            []));

        Assert.Equal(2, result.Lines.Count);

        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, result);
        PrepaymentDraft item = Assert.Single(draft.Prepayments);

        Assert.Equal(("", "", "", "476,00"), (item.NetAmount, item.VatRate, item.TaxAmount, item.GrossAmount));
        Assert.Contains("fehlt der Steuersatz", PrefillNotice.Describe(summary), StringComparison.Ordinal);
        Assert.Contains(draft.TryBuildInvoice(out _).Findings, finding => finding.RuleId == "APP-EDT-041");

        item.VatRate = "19";
        Assert.Equal(("400,00", "76,00", "476,00"), (item.NetAmount, item.TaxAmount, item.GrossAmount));

        item.VatRate = "7";
        Assert.Equal(("444,86", "31,14", "476,00"), (item.NetAmount, item.TaxAmount, item.GrossAmount));

        item.NetAmount = "100,00";
        item.VatRate = "19";
        Assert.Equal(("100,00", "19,00", "119,00"), (item.NetAmount, item.TaxAmount, item.GrossAmount));
    }

    [Fact]
    public async Task VollständigBezahlt()
    {
        InvoiceDetectionResult result = await DetectWith(
            [("abzgl. Anzahlung RE-0250", "-1.190,00 EUR"), ("Zahlbetrag", "0,00 EUR")]);

        Assert.Equal(1190.00m, Assert.Single(result.Prepayments).GrossAmount);
        Assert.Equal(0m, result.Totals.Payable?.Value);
    }

    [Fact]
    public async Task StornierteSchlussrechnungNimmtDieAnzahlungMitMinus()
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            ["Stornorechnung", .. Intro, "zu Rechnung RE-0200 vom 10.12.2026"], Columns(),
            [["1", "Montage", "-10", "100,00", "-1.000,00"]],
            [
                ("Gesamt Netto", "-1.000,00 EUR"), ("Umsatzsteuer 19 %", "-190,00 EUR"),
                ("Gesamtbetrag", "-1.190,00 EUR"), ("abzgl. Anzahlung RE-0250", "476,00 EUR"),
                ("Zahlbetrag", "-714,00 EUR"),
            ],
            []));

        InvoiceDraft draft = Prefilled(result);
        Assert.Equal(InvoiceKind.Cancellation, draft.Kind);
        Assert.Equal(("-400,00", "-76,00"), (draft.Prepayments[0].NetAmount, draft.Prepayments[0].TaxAmount));
        Assert.Equal(-714.00m, Calculate(draft)?.DuePayableAmount);
    }

    public static TheoryData<string, string, string> KeineAnzahlung => new()
    {
        { "falsche Rechenprobe", "abzgl. Anzahlung RE-0250=-476,00 EUR", "713,99 EUR" },
        { "bezahlt ohne Anzahlungsrechnung", "Betrag bereits per PayPal bezahlt=-476,00 EUR", "714,00 EUR" },
        { "Skonto", "abzgl. 2 % Skonto=-23,80 EUR", "1.166,20 EUR" },
        { "Skonto neben Anzahlung", "Anzahlung RE-0250=-476,00 EUR|2 % Skonto=-14,28 EUR", "699,72 EUR" },
        { "unbekannter Abzug", "Anzahlung RE-0250=-476,00 EUR|Sicherheitseinbehalt=-59,50 EUR", "654,50 EUR" },
        { "Skonto als Hinweis dazwischen", "Anzahlung RE-0250=-476,00 EUR|2 % Skonto=14,28 EUR", "714,00 EUR" },
        { "ungeklärter Betrag dazwischen", "Anzahlung RE-0250=-476,00 EUR|Gewährleistung=59,50 EUR", "714,00 EUR" },
        { "falsche Summe", "Anzahlung RE-0250=-476,00 EUR|Summe Anzahlungen=-500,00 EUR", "714,00 EUR" },
    };

    [Theory]
    [MemberData(nameof(KeineAnzahlung))]
    public async Task WasNichtEindeutigIstWirdNichtÜbernommen(string reason, string rows, string payable)
    {
        InvoiceDetectionResult result = await DetectWith(
        [
            .. rows.Split('|').Select(row => (row.Split('=')[0], row.Split('=')[1])),
            ("Zahlbetrag", payable),
        ]);

        Assert.True(result.Prepayments.Count == 0, reason);
        Assert.Empty(Prefilled(result).Prepayments);
    }

    /// <summary>Vor der Steuer abgezogen mindert die Anzahlung den Nettobetrag. Das ist ein anderer Aufbau.</summary>
    [Fact]
    public async Task NettomethodeWirdVerworfen()
    {
        InvoiceDetectionResult result = await Detect(LayoutTablePdf.CreateInvoice(
            Intro, Columns(), Rows,
            [
                ("Zwischensumme", "1.000,00 EUR"), ("abzgl. Anzahlung RE-0250 netto", "-400,00 EUR"),
                ("Nettobetrag", "600,00 EUR"), ("Umsatzsteuer 19 %", "114,00 EUR"), ("Gesamtbetrag", "714,00 EUR"),
            ],
            []));

        Assert.Empty(result.Lines);
        Assert.Empty(result.Prepayments);
    }

    [Fact]
    public async Task OhneZahlbetragGibtEsKeineRechenprobe()
    {
        InvoiceDetectionResult result = await DetectWith([("abzgl. Anzahlung RE-0250", "-476,00 EUR")]);

        Assert.Empty(result.Prepayments);
        Assert.Single(result.Lines);
    }

    [Theory]
    [InlineData("abzgl. Anzahlung zu Auftrag AB-4711")]
    [InlineData("abzgl. Anzahlung laut Lieferschein LS-4711")]
    [InlineData("abzgl. Anzahlung 2026")]
    [InlineData("abzgl. Anzahlung RE-0250 und RE-0260")]
    public async Task FremdeNummernWerdenNichtZurAnzahlungsrechnung(string label)
    {
        InvoiceDetectionResult result = await DetectWith([(label, "-476,00 EUR"), ("Zahlbetrag", "714,00 EUR")]);

        Assert.Null(Assert.Single(result.Prepayments).InvoiceNumber);
    }

    [Fact]
    public async Task ErfassteAnzahlungBleibtAlleinStehen()
    {
        InvoiceDetectionResult result = await DetectWith(
            [("abzgl. Anzahlung RE-0250", "-476,00 EUR"), ("Zahlbetrag", "714,00 EUR")]);
        var draft = new InvoiceDraft();
        PrepaymentDraft own = draft.AddPrepayment();

        PrefillSummary summary = DraftPrefiller.Apply(draft, result);

        Assert.Same(own, Assert.Single(draft.Prepayments));
        Assert.Contains("1 erkannte Anzahlung wurde nicht übernommen", PrefillNotice.Describe(summary), StringComparison.Ordinal);
    }

    /// <summary>Rundung: 100,01 brutto sind 84,04 netto und 15,97 Steuer.</summary>
    [Fact]
    public void DerBruttobetragBleibtAufDenCentErhalten()
    {
        for (int cent = 0; cent < 60; cent++)
        {
            decimal gross = 100m + (cent / 100m);
            DetectedPrepayment item = PrepaymentDetector.Complete(new DetectedPrepayment(gross, null, null), 19m);
            var draft = new PrepaymentDraft { PrintedGross = gross, VatRate = "19" };

            Assert.Equal(gross, item.NetAmount + item.TaxAmount);
            Assert.True(InvoiceDraft.TryParseDecimal(draft.GrossAmount, out decimal shown));
            Assert.Equal(gross, shown);
        }
    }

    private static readonly string[] Intro =
        ["Schlussrechnung", "Rechnungsnummer: RE-0310", "Rechnungsdatum: 15.12.2026", "Leistungsdatum: 14.12.2026"];

    private static readonly string[][] Rows = [["1", "Montage", "10", "100,00", "1.000,00"]];

    private Task<InvoiceDetectionResult> DetectWith(IReadOnlyList<(string Label, string Amount)> below)
        => Detect(LayoutTablePdf.CreateInvoice(
            Intro, Columns(), Rows,
            [
                ("Gesamt Netto", "1.000,00 EUR"), ("Umsatzsteuer 19 %", "190,00 EUR"),
                ("Gesamtbetrag", "1.190,00 EUR"), .. below,
            ],
            []));

    private static TableColumn[] Columns()
        =>
        [
            TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75),
            TableColumn.Text("Menge", 230), TableColumn.Money("Einzelpreis", 290, 340),
            TableColumn.Money("Gesamtpreis", 480, 535),
        ];
}
