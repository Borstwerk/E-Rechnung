using System.Text;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using EInvoiceSender.Core.Zugferd;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-071-DET-01 – Positionen mit 0 % Steuer.
///
/// Gelesen wird die Zahl, nicht der Grund: Die Steuerkategorie steht nur fest,
/// wenn die Rechnung genau einen Grund ausdrücklich nennt. Sonst bleibt sie
/// offen, und das Formular verlangt sie vor der Ausgabe.
/// </summary>
public sealed class ZeroRatePositionTests : IDisposable
{
    private static readonly (string Label, string Amount)[] OnlyGross = [("Rechnungsbetrag", "107,00")];

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    // --------------------------------------------------------------- Gründe

    [Theory]
    [InlineData("Steuerfreie innergemeinschaftliche Lieferung", VatCategory.IntraCommunitySupply)]
    [InlineData("Innergemeinschaftliche Lieferungen sind steuerfrei.", VatCategory.IntraCommunitySupply)]
    [InlineData("Steuerfrei nach § 4 Nr. 1b UStG", VatCategory.IntraCommunitySupply)]
    [InlineData("Steuerfrei nach § 4 Nr. 1 b) UStG", VatCategory.IntraCommunitySupply)]
    [InlineData("Steuerfrei nach § 4 Nr. 1 Buchst. b i.V.m. § 6a UStG", VatCategory.IntraCommunitySupply)]
    [InlineData("Steuerfrei gemäß § 6a Abs. 1 Umsatzsteuergesetz", VatCategory.IntraCommunitySupply)]
    [InlineData("Steuerschuldnerschaft des Leistungsempfängers", VatCategory.ReverseCharge)]
    [InlineData("Reverse Charge", VatCategory.ReverseCharge)]
    [InlineData("Es gilt das Reverse-Charge-Verfahren.", VatCategory.ReverseCharge)]
    [InlineData("Der Empfänger schuldet die Steuer nach § 13b UStG.", VatCategory.ReverseCharge)]
    [InlineData("Steuerschuldnerschaft des Leistungsempfängers (§ 13b Abs. 5 UStG)", VatCategory.ReverseCharge)]
    [InlineData("Steuerfreie Ausfuhrlieferung", VatCategory.ExportOutsideEu)]
    [InlineData("Steuerfrei nach § 4 Nr. 1a UStG", VatCategory.ExportOutsideEu)]
    [InlineData("Steuerfrei nach § 4 Nr. 1 lit. a in Verbindung mit § 6 UStG", VatCategory.ExportOutsideEu)]
    [InlineData("Steuerfrei nach § 6 UStG", VatCategory.ExportOutsideEu)]
    [InlineData("Gemäß § 19 UStG wird keine Umsatzsteuer berechnet.", VatCategory.Exempt)]
    public async Task GenannterGrundBestimmtDieKategorie(string note, VatCategory expected)
    {
        InvoiceDetectionResult withoutColumn = await Detect(OnlyGross, note);
        InvoiceDetectionResult withColumn = await DetectWithRates(["0 %", "0 %"], OnlyGross, note);

        Assert.All([withoutColumn, withColumn], result =>
        {
            Assert.Equal(["Unkraut entfernt", "Reinigungsmittel"], result.Lines.Select(line => line.Name));
            Assert.All(result.Lines, line =>
            {
                Assert.Equal(expected, line.VatCategory);
                Assert.Equal(0m, line.VatRate);
            });
        });
    }

    /// <summary>Ohne genau einen Grund wird keiner geraten.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("Alle Beträge umsatzsteuerfrei")]
    [InlineData("Umsatzsteuerfrei nach § 4 Nr. 21 UStG")]
    [InlineData("Steuerfrei nach § 4 Nr. 1 UStG")]
    [InlineData("Es gilt § 6 unserer Geschäftsbedingungen.")]
    [InlineData("Haftung nach § 6 BGB, Steuern nach UStG")]
    [InlineData("Lagerung nach § 6b UStG")]
    [InlineData("Lieferung innerhalb der EU")]
    [InlineData("§ 13b UStG findet keine Anwendung.")]
    [InlineData("Dies ist keine innergemeinschaftliche Lieferung.")]
    [InlineData("Keine Steuerschuldnerschaft des Leistungsempfängers")]
    [InlineData("Reverse Charge oder Ausfuhrlieferung")]
    public async Task OhneEindeutigenGrundBleibtDieKategorieOffen(string note)
    {
        InvoiceDetectionResult result = await DetectWithRates(["0 %", "0,00 %"], OnlyGross, note);

        Assert.Equal(2, result.Lines.Count);
        Assert.All(result.Lines, line =>
        {
            Assert.Equal(VatCategory.StandardRate, line.VatCategory);
            Assert.Equal(0m, line.VatRate);
        });
    }

    /// <summary>§ 19 gilt für die ganze Rechnung und geht wie bisher vor.</summary>
    [Fact]
    public async Task KleinunternehmerGehtVor()
        => Assert.All(
            (await Detect(OnlyGross, "Gemäß § 19 UStG ohne Umsatzsteuer.", "Reverse Charge")).Lines,
            line => Assert.Equal(VatCategory.Exempt, line.VatCategory));

    // ------------------------------------------------------ Woher die Null kommt

    /// <summary>Ohne Steuerspalte braucht es den Satz 0 % oder einen Grund.</summary>
    [Theory]
    [InlineData("Umsatzsteuer 0 %", 2)]
    [InlineData("Alle Beträge umsatzsteuerfrei, 0 %", 2)]
    [InlineData("Alle Beträge umsatzsteuerfrei", 0)]
    [InlineData("Umsatzsteuer 0 % oder 19 %", 0)]
    [InlineData("", 0)]
    public async Task OhneSteuerspalteMussDasDokumentNullNennen(string note, int expected)
        => Assert.Equal(expected, (await Detect(OnlyGross, note)).Lines.Count);

    [Theory]
    [InlineData("0 %", 2)]
    [InlineData("0,00 %", 2)]
    [InlineData("0", 2)]
    [InlineData("", 0)]
    [InlineData("frei", 0)]
    [InlineData("5 %", 0)]
    public async Task DieSteuerspalteMussDieNullAusdrücklichNennen(string rate, int expected)
        => Assert.Equal(expected, (await DetectWithRates([rate, "0 %"], OnlyGross)).Lines.Count);

    // ------------------------------------------------------------ Summenprobe

    /// <summary>So steht es meist da: Netto, eine Steuerzeile mit null und der Gesamtbetrag.</summary>
    [Theory]
    [InlineData("Umsatzsteuer 0 %")]
    [InlineData("zzgl. 0 % MwSt.")]
    [InlineData("USt. 0,00 %")]
    public async Task SummenblockMitNullSteuerWirdGelesen(string label)
    {
        (string, string)[] totals = [("Gesamt Netto", "107,00"), (label, "0,00"), ("Rechnungsbetrag", "107,00")];

        Assert.Equal(2, (await Detect(totals)).Lines.Count);
        Assert.Equal(2, (await DetectWithRates(["0 %", "0 %"], totals)).Lines.Count);
    }

    [Fact]
    public async Task NullUndNeunzehnProzentStehenNebeneinander()
    {
        InvoiceDetectionResult result = await DetectWithRates(
            ["0 %", "19 %"],
            [("Gesamt Netto", "107,00"), ("Umsatzsteuer 19 %", "3,23"), ("Rechnungsbetrag", "110,23")],
            "Steuerfreie innergemeinschaftliche Lieferung");

        Assert.Equal(
            [(VatCategory.IntraCommunitySupply, 0m), (VatCategory.StandardRate, 19m)],
            result.Lines.Select(line => (line.VatCategory, line.VatRate)));
    }

    /// <summary>Ausgewiesene Steuer widerspricht einer Tabelle, in der nur 0 % steht.</summary>
    [Fact]
    public async Task AusgewieseneSteuerVerwirftReineNullzeilen()
    {
        Assert.Empty((await DetectWithRates(
            ["0 %", "0 %"],
            [("Gesamt Netto", "107,00"), ("Umsatzsteuer", "20,33"), ("Rechnungsbetrag", "127,33")])).Lines);
        Assert.Empty((await Detect(
            [("Gesamt Netto", "107,00"), ("Umsatzsteuer", "20,33"), ("Rechnungsbetrag", "127,33")],
            "Reverse Charge")).Lines);
    }

    [Fact]
    public async Task AbweichendeSummeVerwirftDiePositionen()
        => Assert.Empty((await DetectWithRates(["0 %", "0 %"], [("Rechnungsbetrag", "108,00")])).Lines);

    /// <summary>Ein Hinweis in den Bedingungen ändert an einer Rechnung mit 19 % nichts.</summary>
    [Fact]
    public async Task GrundÄndertPositionenMitSteuerNicht()
        => Assert.All(
            (await DetectWithRates(
                ["19 %", "19 %"],
                [("Gesamt Netto", "107,00"), ("Umsatzsteuer 19 %", "20,33"), ("Rechnungsbetrag", "127,33")],
                "Bei Bauleistungen gilt § 13b UStG.")).Lines,
            line => Assert.Equal((VatCategory.StandardRate, 19m), (line.VatCategory, line.VatRate)));

    // -------------------------------------------------------------- Formular

    [Theory]
    [InlineData("Reverse Charge", VatCategory.ReverseCharge, "Steuerschuldnerschaft des Leistungsempfängers")]
    [InlineData("§ 6a UStG", VatCategory.IntraCommunitySupply, "Steuerfreie innergemeinschaftliche Lieferung")]
    [InlineData("Ausfuhrlieferung", VatCategory.ExportOutsideEu, "Steuerfreie Ausfuhrlieferung")]
    public async Task DasFormularNenntHerkunftUndBegründung(string note, VatCategory category, string reason)
    {
        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, await Detect(OnlyGross, note));

        Assert.All(draft.Lines, line => Assert.Equal((category, "0"), (line.VatCategory, line.VatRate)));
        Assert.Equal(reason, Assert.Single(draft.ExemptionReasons).Reason);
        Assert.Contains(
            $"Die Steuerkategorie „{category.ToDisplayText()}“ stammt aus einem Hinweis in der Rechnung. "
            + "Bitte prüfen Sie, ob sie zutrifft.",
            PrefillNotice.Describe(summary), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OffeneKategorieWirdGenanntUndSperrtDieAusgabe()
    {
        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, await DetectWithRates(["0 %", "0 %"], OnlyGross));
        Complete(draft);

        Assert.Contains(
            "Bei 2 Positionen mit 0 % Steuer nennt die Rechnung keinen eindeutigen Grund. Bitte wählen Sie die "
            + "Steuerkategorie; die erste Auswahl gilt für alle noch offenen Positionen.",
            PrefillNotice.Describe(summary), StringComparison.Ordinal);
        Assert.Empty(draft.ExemptionReasons);
        Assert.Contains(Findings(draft), finding => finding.RuleId == "APP-VAT-003");
    }

    [Fact]
    public async Task EineAuswahlGiltFürAlleOffenenPositionen()
    {
        InvoiceDraft draft = await OpenDraft();

        draft.Lines[1].VatCategory = VatCategory.ReverseCharge;

        Assert.All(draft.Lines, line => Assert.Equal(VatCategory.ReverseCharge, line.VatCategory));

        // Danach ist nichts mehr offen: Jede weitere Änderung gilt nur dort.
        draft.Lines[0].VatCategory = VatCategory.Exempt;
        Assert.Equal(VatCategory.ReverseCharge, draft.Lines[1].VatCategory);
    }

    /// <summary>Ein Rabatt auf die ganze Rechnung braucht dieselbe Kategorie wie seine Positionen.</summary>
    [Fact]
    public async Task DieAuswahlGiltAuchFürDenErkanntenRabatt()
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, await DetectWithRates(
            ["0 %", "0 %"],
            [("Zwischensumme", "107,00"), ("Rabatt", "-7,00"), ("Gesamt Netto", "100,00"), ("Rechnungsbetrag", "100,00")]));
        AllowanceChargeDraft allowance = Assert.Single(draft.AllowancesAndCharges);
        Assert.Equal((VatCategory.StandardRate, "0"), (allowance.VatCategory, allowance.VatRate));

        draft.Lines[0].VatCategory = VatCategory.ReverseCharge;

        Assert.Equal(VatCategory.ReverseCharge, draft.Lines[1].VatCategory);
        Assert.Equal(VatCategory.ReverseCharge, allowance.VatCategory);
    }

    /// <summary>Eine selbst angelegte oder schon geänderte Position ändert sich nie mit.</summary>
    [Fact]
    public async Task EigeneAngabenÄndernSichNichtMit()
    {
        InvoiceDraft draft = await OpenDraft();
        InvoiceLineDraft own = draft.AddLine();
        own.VatRate = "0";
        draft.Lines[0].VatRate = "19";

        draft.Lines[1].VatCategory = VatCategory.ExportOutsideEu;

        Assert.Equal((VatCategory.StandardRate, "19"), (draft.Lines[0].VatCategory, draft.Lines[0].VatRate));
        Assert.Equal(VatCategory.StandardRate, own.VatCategory);
    }

    [Fact]
    public async Task EigenePositionLöstKeineAuswahlAus()
    {
        InvoiceDraft draft = await OpenDraft();

        draft.AddLine().VatCategory = VatCategory.Exempt;

        Assert.All(draft.Lines.Take(2), line => Assert.Equal(VatCategory.StandardRate, line.VatCategory));
    }

    [Theory]
    [InlineData("Reverse Charge", "AE")]
    [InlineData("Steuerfreie innergemeinschaftliche Lieferung", "K")]
    [InlineData("Steuerfreie Ausfuhrlieferung", "G")]
    public async Task DerWegLäuftBisZurXmlDurch(string note, string code)
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, await DetectWithRates(["0 %", "0 %"], OnlyGross, note));
        Complete(draft);

        Assert.DoesNotContain(Findings(draft), finding => finding.Severity == FindingSeverity.Error);
        draft.TryBuildInvoice(out Invoice? invoice);
        string xml = Encoding.UTF8.GetString(
            new CiiInvoiceWriter().Write(invoice!, InvoiceCalculator.Calculate(invoice!)));
        Assert.Contains($"<ram:CategoryCode>{code}</ram:CategoryCode>", xml, StringComparison.Ordinal);
        Assert.DoesNotContain("<ram:CategoryCode>S</ram:CategoryCode>", xml, StringComparison.Ordinal);
    }

    // ----------------------------------------------------------- Hilfsmittel

    private async Task<InvoiceDraft> OpenDraft()
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, await DetectWithRates(["0 %", "0 %"], OnlyGross));
        Assert.Equal(2, draft.Lines.Count);

        return draft;
    }

    private static IReadOnlyList<ValidationFinding> Findings(InvoiceDraft draft)
    {
        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        return invoice is null
            ? report.Findings
            : [.. report.Findings, .. new En16931RuleValidator()
                .Validate(invoice, InvoiceCalculator.Calculate(invoice)).Findings];
    }

    private static void Complete(InvoiceDraft draft)
    {
        draft.SellerName = "Nordlicht Handel GmbH";
        draft.SellerStreet = "Hafenweg 3";
        draft.SellerPostalCode = "20095";
        draft.SellerCity = "Hamburg";
        draft.SellerCountry = "DE";
        draft.SellerVatId = "DE136695976";
        draft.BuyerName = "Wiener Handel GmbH";
        draft.BuyerStreet = "Ringstraße 1";
        draft.BuyerPostalCode = "1010";
        draft.BuyerCity = "Wien";
        draft.BuyerCountry = "AT";
        draft.BuyerVatId = "ATU13585627";
        draft.DeliveryCountry = "AT";
        draft.DeliveryDate = new DateOnly(2026, 12, 14);
        draft.DueDate = new DateOnly(2026, 12, 29);
        draft.BankAccountHolder = "Nordlicht Handel GmbH";
        draft.BankIban = "DE89370400440532013000";
        draft.Lines[1].Unit = "C62";
    }

    private Task<InvoiceDetectionResult> Detect(
        IReadOnlyList<(string Label, string Amount)> totals, params string[] notes)
        => DetectPage(
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
                TableColumn.Text("Menge", 250), TableColumn.Money("Einzelpreis/€", 330, 390),
                TableColumn.Money("Gesamt/€", 455, 500),
            ],
            [
                ["1", "Unkraut entfernt", "4,5 Std.", "20,00", "90,00"],
                ["2", "Reinigungsmittel", "1", "17,00", "17,00"],
            ],
            totals, notes);

    private Task<InvoiceDetectionResult> DetectWithRates(
        string[] rates, IReadOnlyList<(string Label, string Amount)> totals, params string[] notes)
        => DetectPage(
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
                TableColumn.Text("Menge", 250), TableColumn.Money("Einzelpreis", 320, 375),
                TableColumn.Text("USt.", 415), TableColumn.Money("Gesamt", 480, 520),
            ],
            [
                ["1", "Unkraut entfernt", "4,5 Std.", "20,00", rates[0], "90,00"],
                ["2", "Reinigungsmittel", "1", "17,00", rates[1], "17,00"],
            ],
            totals, notes);

    private async Task<InvoiceDetectionResult> DetectPage(
        IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<(string Label, string Amount)> totals,
        IReadOnlyList<string> notes)
    {
        string path = TestPdfFactory.WriteToTempFile(LayoutTablePdf.CreateInvoice(
            ["Rechnung Nr. 2026-10001", "Datum: 15.12.2026"], columns, rows, totals,
            [.. notes.Where(note => note.Length > 0)]));
        _temporaryFiles.Add(path);

        return await _detector.DetectAsync(path, null, TestContext.Current.CancellationToken);
    }

    public void Dispose()
    {
        foreach (string path in _temporaryFiles.Where(File.Exists))
        {
            File.Delete(path);
        }
    }
}
