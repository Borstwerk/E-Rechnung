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
/// ER-033-DET-01 – Positionen einer Rechnung nach § 19 UStG.
///
/// Auslöser ist ausschließlich die ausdrückliche Nennung der Vorschrift. Ein
/// fehlender Steuersatz allein sagt nichts und lässt die Positionen leer.
/// </summary>
public sealed class SmallBusinessPositionTests : IDisposable
{
    private const string Note =
        "Als Kleinunternehmer im Sinne von § 19 Abs. 1 UStG wird Umsatzsteuer nicht berechnet!";

    private const string Reason = "Steuerbefreiung für Kleinunternehmer (§ 19 UStG)";

    private static readonly (string Label, string Amount)[] OnlyGross = [("Rechnungsbetrag", "107,00")];

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    // ------------------------------------------------------------ Auslöser

    [Theory]
    [InlineData(Note)]
    [InlineData("Gemäß § 19 UStG wird keine Umsatzsteuer berechnet.")]
    [InlineData("Gemäß §19 UStG enthält der Rechnungsbetrag keine Umsatzsteuer.")]
    [InlineData("Kein Ausweis von Umsatzsteuer nach § 19 (1) UStG.")]
    [InlineData("Steuerfrei nach § 19 des Umsatzsteuergesetzes")]
    [InlineData("Umsatzsteuerfrei nach § 19 Absatz 1 Satz 1 Umsatzsteuergesetz")]
    [InlineData("In Anwendung des § 19 Abs. 1 UStG wird keine Umsatzsteuer ausgewiesen.")]
    [InlineData("Steuerbefreiung für Kleinunternehmer (§ 19 UStG)")]
    public async Task NennungDerVorschriftÜbernimmtDiePositionenSteuerfrei(string note)
    {
        InvoiceDetectionResult result = await Detect(OnlyGross, note);

        Assert.Equal(["Unkraut entfernt", "Reinigungsmittel"], result.Lines.Select(line => line.Name));
        Assert.Equal([4.5m, 1m], result.Lines.Select(line => line.Quantity));
        Assert.Equal(["HUR", null], result.Lines.Select(line => line.UnitCode));
        Assert.All(result.Lines, line =>
        {
            Assert.Equal(VatCategory.Exempt, line.VatCategory);
            Assert.Equal(0m, line.VatRate);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("Kleinunternehmer")]
    [InlineData("Es gilt § 19 unserer Geschäftsbedingungen.")]
    [InlineData("Umsatzsteuerfrei nach § 4 Nr. 21 UStG")]
    [InlineData("Besteuerung nach § 19a UStG")]
    public async Task OhneNennungDerVorschriftBleibenDiePositionenLeer(string note)
        => Assert.Empty((await Detect(OnlyGross, note)).Lines);

    /// <summary>Seit ER-071-DET-01 werden diese Positionen gelesen, aber nie nach § 19 UStG.</summary>
    [Theory]
    [InlineData("Alle Beträge umsatzsteuerfrei, 0 %")]
    [InlineData("Umsatzsteuer 0 %")]
    [InlineData("§ 13b UStG und § 19 BGB")]
    public async Task AndereAngabenErgebenKeineKleinunternehmerrechnung(string note)
    {
        InvoiceDetectionResult result = await Detect(OnlyGross, note);

        Assert.Equal(2, result.Lines.Count);
        Assert.All(result.Lines, line => Assert.NotEqual(VatCategory.Exempt, line.VatCategory));
    }

    [Theory]
    [InlineData("§ 19 UStG findet keine Anwendung.")]
    [InlineData("§ 19 UStG ist nicht anwendbar.")]
    [InlineData("§ 19 UStG wird nicht angewendet.")]
    [InlineData("Auf die Anwendung von § 19 UStG wurde verzichtet.")]
    [InlineData("Verzicht nach § 19 Abs. 2 UStG")]
    [InlineData("Option zur Regelbesteuerung nach § 19 Abs. 3 UStG")]
    [InlineData("Wir sind kein Kleinunternehmer im Sinne von § 19 UStG.")]
    [InlineData("Die Regelung nach § 19 UStG gilt nicht.")]
    public async Task AusgeschlosseneVorschriftGiltNichtAlsBefreiung(string note)
        => Assert.Empty((await Detect(OnlyGross, note)).Lines);

    /// <summary>Der Ausschluss kann umbrochen in der Nachbarzeile stehen.</summary>
    [Theory]
    [InlineData("Die Regelung nach § 19 UStG findet", "keine Anwendung.")]
    [InlineData("Wir sind kein Kleinunternehmer", "im Sinne von § 19 UStG.")]
    [InlineData("Die Regelung nach § 19 UStG wird nicht", "angewendet.")]
    public async Task UmbrochenerAusschlussGiltEbenfalls(params string[] note)
        => Assert.Empty((await Detect(OnlyGross, note)).Lines);

    // --------------------------------------------------------- Widersprüche

    [Fact]
    public async Task AusgewieseneUmsatzsteuerWiderspricht()
    {
        Assert.Empty((await Detect(
            [("Umsatzsteuer", "17,08"), ("Rechnungsbetrag", "107,00")], Note)).Lines);
        Assert.Empty((await Detect(OnlyGross, Note, "Sonst gelten 19 % Umsatzsteuer.")).Lines);
    }

    [Fact]
    public async Task AusgewieseneNullIstKeinWiderspruch()
        => Assert.Equal(2, (await Detect(
            [("Umsatzsteuer 0 %", "0,00"), ("Rechnungsbetrag", "107,00")], Note)).Lines.Count);

    /// <summary>Jeder sicher erkannte Betrag muss zu den Positionen passen.</summary>
    [Fact]
    public async Task AbweichendeSummeVerwirftDiePositionen()
    {
        Assert.Empty((await Detect([("Rechnungsbetrag", "108,00")], Note)).Lines);
        Assert.Empty((await Detect(
            [("Gesamt Netto", "107,00"), ("Rechnungsbetrag", "127,33")], Note)).Lines);
        Assert.Empty((await Detect(
            [("Rechnungsbetrag", "107,00"), ("Zahlbetrag", "57,00")], Note)).Lines);
    }

    [Theory]
    [InlineData("Nettobetrag")]
    [InlineData("Zahlbetrag")]
    [InlineData("Gesamtbetrag")]
    public async Task EinSichererBetragGenügt(string label)
        => Assert.Equal(2, (await Detect([(label, "107,00")], Note)).Lines.Count);

    // -------------------------------------------------------- Steuerspalte

    [Theory]
    [InlineData("0 %", 1)]
    [InlineData("0,00 %", 1)]
    [InlineData("", 1)]
    [InlineData("19 %", 0)]
    [InlineData("frei", 0)]
    public async Task SteuerspalteMussLeerOderNullSein(string rate, int expected)
    {
        InvoiceDetectionResult result = await DetectPage(
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
                TableColumn.Text("Menge", 250), TableColumn.Money("Einzelpreis", 320, 375),
                TableColumn.Text("USt.", 415), TableColumn.Money("Gesamt", 480, 520),
            ],
            [["1", "Unkraut entfernt", "4,5 Std.", "20,00", rate, "90,00"]],
            [("Rechnungsbetrag", "90,00")],
            [Note]);

        Assert.Equal(expected, result.Lines.Count);
    }

    /// <summary>Der Hinweis direkt unter der Tabelle ist keine Beschreibung.</summary>
    [Fact]
    public async Task HinweisInDerTabelleWirdNichtZurBeschreibung()
    {
        InvoiceDetectionResult result = await DetectPage(
            Columns(),
            [["1", "Unkraut entfernt", "4,5 Std.", "20,00", "90,00"], ["", "steuerfrei § 19 UStG", "", "", ""]],
            [("Rechnungsbetrag", "90,00")],
            []);

        Assert.All(result.Lines, line => Assert.Null(line.Description));
    }

    // ----------------------------------------------- Älterer IHK-Aufbau

    /// <summary>
    /// Die Spalten der älteren Musterrechnung einer IHK. Der Positionstext
    /// reicht dort über die Mitte zur Mengenspalte hinaus.
    /// </summary>
    [Fact]
    public async Task LangerTextVorDerMengenspalteBleibtBezeichnung()
    {
        InvoiceDetectionResult result = await DetectPage(
            IhkColumns(),
            [
                ["1", "Hecke geschnitten und Laub entsorgt", "4,5 Std.", "20,00", "90,00"],
                ["2", "Weiterberechnung Gartenabfallsäcke", "1", "17,00", "17,00"],
            ],
            [("Rechnungsbetrag", "107,00")],
            [Note]);

        Assert.Equal(
            ["Hecke geschnitten und Laub entsorgt", "Weiterberechnung Gartenabfallsäcke"],
            result.Lines.Select(line => line.Name));
        Assert.Equal([4.5m, 1m], result.Lines.Select(line => line.Quantity));
    }

    /// <summary>
    /// Ab der nächsten Beschriftung gehört nichts mehr zur Bezeichnung, auch
    /// wenn der Text bis dicht an die nächste Zelle reicht.
    /// </summary>
    [Fact]
    public async Task DichtFolgendesLieferdatumWirdNichtTeilDerBezeichnung()
    {
        InvoiceDetectionResult result = await DetectPage(
            [
                TableColumn.Text("Pos.", 71), TableColumn.Text("Bezeichnung", 114),
                TableColumn.Text("Lieferdatum", 283), TableColumn.Text("Menge", 365),
                TableColumn.Money("Einzelpreis/€", 420, 472), TableColumn.Money("Gesamt/€", 500, 545),
            ],
            [["1", "Hecke geschnitten und Laub entsorgt", "14.12.2026", "4,5 Std.", "20,00", "90,00"]],
            [("Rechnungsbetrag", "90,00")],
            [Note]);

        Assert.Equal("Hecke geschnitten und Laub entsorgt", Assert.Single(result.Lines).Name);
    }

    // --------------------------------------------------- Entwurf und XML

    [Fact]
    public async Task DerEntwurfTrägtKategorieSatzUndBegründung()
    {
        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, await Detect(OnlyGross, Note));

        Assert.All(draft.Lines, line =>
        {
            Assert.Equal(VatCategory.Exempt, line.VatCategory);
            Assert.Equal("0", line.VatRate);
        });

        ExemptionReasonDraft reason = Assert.Single(draft.ExemptionReasons);
        Assert.Equal(Reason, reason.Reason);

        Assert.Contains(
            "Die Steuerbefreiung stammt aus dem Hinweis auf § 19 UStG. Bitte prüfen Sie, ob sie zutrifft.",
            PrefillNotice.Describe(summary),
            StringComparison.Ordinal);
    }

    /// <summary>Selbst erfasste Positionen bleiben mitsamt ihrer Begründung unberührt.</summary>
    [Fact]
    public async Task VorhandenePositionenBleibenUnberührt()
    {
        var draft = new InvoiceDraft();
        draft.AddLine().VatCategory = VatCategory.Exempt;
        draft.UpdateExemptionReasons();

        PrefillSummary summary = DraftPrefiller.Apply(draft, await Detect(OnlyGross, Note));

        Assert.Single(draft.Lines);
        Assert.Empty(Assert.Single(draft.ExemptionReasons).Reason);
        Assert.DoesNotContain("§ 19", PrefillNotice.Describe(summary), StringComparison.Ordinal);
    }

    /// <summary>Kategorie E von Hand gewählt: Der Grund bleibt weiterhin offen.</summary>
    [Fact]
    public void VonHandGewählteBefreiungBleibtOhneBegründung()
    {
        var draft = new InvoiceDraft();
        draft.AddLine().VatCategory = VatCategory.Exempt;
        draft.UpdateExemptionReasons();

        Assert.Empty(Assert.Single(draft.ExemptionReasons).Reason);
    }

    [Fact]
    public async Task DerWegLäuftBisZurXmlDurch()
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, await Detect(OnlyGross, Note));
        SmallBusinessDraft.Complete(draft);

        ValidationReport report = draft.TryBuildInvoice(out Invoice? invoice);

        Assert.False(report.HasErrors, string.Join("; ", report.Findings.Select(f => f.Message)));
        InvoiceTotals totals = InvoiceCalculator.Calculate(invoice!);
        Assert.False(new En16931RuleValidator().Validate(invoice!, totals).HasErrors);
        Assert.Equal(107.00m, totals.GrandTotal);
        Assert.Equal(0m, totals.TaxTotal);

        string xml = Encoding.UTF8.GetString(new CiiInvoiceWriter().Write(invoice!, totals));
        Assert.Contains($"<ram:ExemptionReason>{Reason}</ram:ExemptionReason>", xml, StringComparison.Ordinal);
    }

    // --------------------------------------------------------- Hilfsmittel

    private static TableColumn[] Columns() =>
    [
        TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
        TableColumn.Text("Menge", 250), TableColumn.Money("Einzelpreis/€", 330, 390),
        TableColumn.Money("Gesamt/€", 455, 500),
    ];

    private static TableColumn[] IhkColumns() =>
    [
        TableColumn.Text("Pos.", 71), TableColumn.Text("Bezeichnung", 114),
        TableColumn.Text("Menge", 319), TableColumn.Money("Einzelpreis/€", 379, 432),
        TableColumn.Money("Gesamt/€", 483, 525),
    ];

    private Task<InvoiceDetectionResult> Detect(
        IReadOnlyList<(string Label, string Amount)> totals, params string[] notes)
        => DetectPage(
            Columns(),
            [
                ["1", "Unkraut entfernt", "4,5 Std.", "20,00", "90,00"],
                ["2", "Reinigungsmittel", "1", "17,00", "17,00"],
            ],
            totals,
            [.. notes.Where(note => note.Length > 0)]);

    private async Task<InvoiceDetectionResult> DetectPage(
        IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<(string Label, string Amount)> totals,
        IReadOnlyList<string> notes)
    {
        string path = TestPdfFactory.WriteToTempFile(LayoutTablePdf.CreateInvoice(
            ["Rechnung Nr. 2026-10001", "Datum: 15.12.2026"], columns, rows, totals, notes));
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

    /// <summary>Kopfdaten, die keine Positionstabelle liefert.</summary>
    private static class SmallBusinessDraft
    {
        public static void Complete(InvoiceDraft draft)
        {
            draft.SellerName = "Erika Beispiel";
            draft.SellerStreet = "Gartenweg 3";
            draft.SellerPostalCode = "18055";
            draft.SellerCity = "Rostock";
            draft.SellerCountry = "DE";
            draft.SellerTaxNumber = "081/234/56789";
            draft.SellerIdentifier = "L-4711";
            draft.BuyerName = "Nordlicht Handel GmbH";
            draft.BuyerStreet = "Hafenweg 3";
            draft.BuyerPostalCode = "20095";
            draft.BuyerCity = "Hamburg";
            draft.BuyerCountry = "DE";
            draft.DeliveryDate = new DateOnly(2026, 12, 14);
            draft.DueDate = new DateOnly(2026, 12, 29);
            draft.BankAccountHolder = "Erika Beispiel";
            draft.BankIban = "DE89370400440532013000";
            draft.Lines[1].Unit = "C62";
        }
    }
}
