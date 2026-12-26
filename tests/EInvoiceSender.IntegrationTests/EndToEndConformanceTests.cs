using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using EInvoiceSender.Core.Zugferd;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.IntegrationTests;

/// <summary>
/// Dauerhafte Ende-zu-Ende-Konformitätstests für die fertige Rechnungsdatei.
///
/// Für jeden Golden Master wird die gesamte Kette geprüft:
/// XML erzeugen, mit dem CEN-Schematron prüfen, in die PDF einbetten, die
/// fertige Datei mit veraPDF und Mustang prüfen, erneut öffnen, die XML
/// extrahieren, auf Gleichheit prüfen und erneut gegen das Schematron laufen
/// lassen. Zusätzlich werden Anhangname, MIME-Typ, Dateibeziehung,
/// Profilkennung und die XMP-Metadaten geprüft.
///
/// Grundsatz: **Eine positive oberste Zusammenfassung genügt nie.** Der
/// Validator-Adapter bewertet jede Teilzusammenfassung einzeln, und diese Tests
/// prüfen zusätzlich, dass überhaupt eine Aussage vorliegt.
///
/// Die Laufzeit ist bewusst in Kauf genommen: Ohne die echten Referenzwerkzeuge
/// wäre die Aussage "normkonform" eine bloße Behauptung.
/// </summary>
[Collection(ExternalValidatorTestGroup.Name)]
// Der Rasterweg in dieser Klasse braucht PDFium.
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public sealed class EndToEndConformanceTests : IDisposable
{
    private readonly ExternalValidatorFixture _fixture;
    private readonly List<string> _temporaryFiles = [];
    private readonly CiiInvoiceWriter _writer = new();
    private readonly CiiInvoiceReader _reader = new();
    private readonly PdfAnalyzer _analyzer;
    private readonly PdfAInvoiceComposer _composer;

    public EndToEndConformanceTests(ExternalValidatorFixture fixture)
    {
        _fixture = fixture;
        _analyzer = new PdfAnalyzer(_reader, NullLogger<PdfAnalyzer>.Instance);
        _composer = new PdfAInvoiceComposer(_analyzer, NullLogger<PdfAInvoiceComposer>.Instance);
    }

    /// <summary>
    /// Die vollständige Kette für einen Golden Master.
    /// </summary>
    [Theory]
    [MemberData(nameof(ValidScenarioKeys))]
    public async Task GesamteKetteIstNormkonform(string key)
    {
        IExternalDocumentValidator validator = _fixture.RequireValidator();
        InvoiceScenario scenario = InvoiceScenarios.ByKey(key);
        InvoiceTotals totals = InvoiceCalculator.Calculate(scenario.Invoice);

        // --- 1. CII-XML erzeugen -------------------------------------------
        byte[] xml = _writer.Write(scenario.Invoice, totals);
        Assert.NotEmpty(xml);

        // --- 2. EN-16931-Schematron auf der erzeugten XML -------------------
        string xmlPath = Temp(xml, ".xml");
        ValidationReport xmlReport = await validator.ValidateAsync(xmlPath, TestContext.Current.CancellationToken);
        AssertPassed(xmlReport, $"Schematron auf der erzeugten XML ({key})");

        // --- 3. In die PDF einbetten ---------------------------------------
        string sourcePdfPath = Temp(TestPdfFactory.CreateSimplePdf());
        byte[] originalSource = await File.ReadAllBytesAsync(sourcePdfPath, TestContext.Current.CancellationToken);

        var request = new PdfACompositionRequest(
            SourcePdfPath: sourcePdfPath,
            InvoiceXml: xml,
            Title: $"Rechnung {scenario.Invoice.InvoiceNumber}",
            Author: scenario.Invoice.Seller.Name,
            Subject: $"Rechnung {scenario.Invoice.InvoiceNumber}",
            CreationDate: new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.FromHours(1)),
            Attachment: _writer.Attachment);

        CompositionResult composition = await _composer.ComposeAsync(request, TestContext.Current.CancellationToken);
        Assert.True(composition.Succeeded, Describe(composition.Report));
        Assert.NotNull(composition.PdfBytes);

        // Das Original darf sich unter keinen Umständen verändert haben.
        Assert.Equal(
            originalSource,
            await File.ReadAllBytesAsync(sourcePdfPath, TestContext.Current.CancellationToken));

        // --- 4./5. PDF/A-3b und Factur-X der fertigen Datei -----------------
        string resultPath = Temp(composition.PdfBytes, ".pdf");
        ValidationReport pdfReport = await validator.ValidateAsync(resultPath, TestContext.Current.CancellationToken);
        AssertPassed(pdfReport, $"veraPDF und Schematron auf der fertigen PDF ({key})");

        // --- 6. Erneut öffnen ---------------------------------------------
        PdfAnalysisResult reopened = await _analyzer.AnalyzeAsync(resultPath, TestContext.Current.CancellationToken);
        Assert.Empty(reopened.UpgradeBlockers);
        Assert.Equal(scenario.Invoice.Lines.Count > 0, reopened.PageCount > 0);

        // --- 7. XML extrahieren und vergleichen -----------------------------
        Assert.True(reopened.HasReadableExistingInvoiceXml, "Die eingebettete XML fehlt.");
        Assert.Equal(xml, reopened.ExistingInvoiceXml);

        // --- 8. Extrahierte XML erneut gegen das Schematron -----------------
        string extractedPath = Temp(reopened.ExistingInvoiceXml!, ".xml");
        ValidationReport extractedReport =
            await validator.ValidateAsync(extractedPath, TestContext.Current.CancellationToken);
        AssertPassed(extractedReport, $"Schematron auf der extrahierten XML ({key})");

        // --- 9. Anhangname, MIME-Typ, Dateibeziehung ------------------------
        EmbeddedFileInfo attachment = Assert.Single(reopened.EmbeddedFiles);
        Assert.Equal("factur-x.xml", attachment.FileName);
        Assert.Equal("text/xml", attachment.MimeType);
        Assert.Equal("/Alternative", attachment.Relationship);
        Assert.Equal(xml.Length, attachment.SizeInBytes);

        // --- 10. Profilkennung ---------------------------------------------
        Assert.Equal(CiiConstants.ProfileEn16931, reopened.ExistingInvoiceProfile);
        Assert.Equal(CiiConstants.ProfileEn16931, _reader.ReadProfileId(reopened.ExistingInvoiceXml!));

        // --- 11. XMP-Metadaten ---------------------------------------------
        Assert.Equal("3", reopened.DeclaredPdfAPart);
        Assert.Equal("B", reopened.DeclaredPdfAConformance);
        AssertXmpContents(composition.PdfBytes);

        // --- 12. Summen im Ergebnis stimmen mit der Berechnung überein -----
        InvoiceEcho? echo = _reader.ReadEcho(reopened.ExistingInvoiceXml!);
        Assert.NotNull(echo);
        Assert.Equal(scenario.Invoice.InvoiceNumber, echo.InvoiceNumber);
        Assert.Equal(totals.LineTotal, echo.LineTotal);
        Assert.Equal(totals.TaxBasisTotal, echo.TaxBasisTotal);
        Assert.Equal(totals.TaxTotal, echo.TaxTotal);
        Assert.Equal(totals.GrandTotal, echo.GrandTotal);
        Assert.Equal(totals.DuePayableAmount, echo.DuePayableAmount);
    }

    /// <summary>
    /// Dieselbe Kette, aber über den Rasterweg.
    ///
    /// **Das ist der Punkt, an dem sich entscheidet, ob der Rasterweg ein Weg
    /// ist oder eine Ausrede.** Eine sichtbare Kopie, die die Referenzwerkzeuge
    /// nicht bestehen würde, wäre kein Ausweg für den Anwender, sondern ein
    /// Versprechen, das erst beim Empfänger platzt. Deshalb läuft hier
    /// dasselbe Freigabegate wie über dem direkten Weg: veraPDF für PDF/A-3b,
    /// das CEN-Schematron für die Rechnungsdaten – auf der fertigen Datei und
    /// noch einmal auf der aus ihr herausgeholten XML.
    ///
    /// Die Ausgangsdatei ist eine, die den direkten Weg nicht gehen kann: ihre
    /// Schrift ist nicht eingebettet.
    /// </summary>
    [Fact]
    public async Task DerRasterwegBestehtDasselbeFreigabegate()
    {
        IExternalDocumentValidator validator = _fixture.RequireValidator();

        InvoiceScenario scenario = InvoiceScenarios.ByKey("01-dienstleistung-19");
        InvoiceTotals totals = InvoiceCalculator.Calculate(scenario.Invoice);
        byte[] xml = _writer.Write(scenario.Invoice, totals);

        byte[] originalBytes = TestPdfFactory.CreatePdfWithNonEmbeddedFont();
        string sourcePdfPath = Temp(originalBytes);

        // Der direkte Weg lehnt diese Datei ab – das ist die Voraussetzung
        // dafür, dass der folgende Nachweis überhaupt etwas aussagt.
        PdfAnalysisResult vorher = await _analyzer.AnalyzeAsync(
            sourcePdfPath, TestContext.Current.CancellationToken);
        Assert.Contains(PdfUpgradeBlocker.FontsNotEmbedded, vorher.UpgradeBlockers);

        var request = new PdfACompositionRequest(
            SourcePdfPath: sourcePdfPath,
            InvoiceXml: xml,
            Title: $"Rechnung {scenario.Invoice.InvoiceNumber}",
            Author: scenario.Invoice.Seller.Name,
            Subject: $"Rechnung {scenario.Invoice.InvoiceNumber}",
            CreationDate: new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.FromHours(1)),
            Attachment: _writer.Attachment);

        CompositionResult composition = await PipelineParts.RasterComposer()
            .ComposeAsync(request, TestContext.Current.CancellationToken);

        Assert.True(composition.Succeeded, Describe(composition.Report));
        Assert.NotNull(composition.PdfBytes);

        // Das Original bleibt byteweise unberührt.
        Assert.Equal(
            originalBytes,
            await File.ReadAllBytesAsync(sourcePdfPath, TestContext.Current.CancellationToken));

        string resultPath = Temp(composition.PdfBytes, ".pdf");
        ValidationReport pdfReport = await validator.ValidateAsync(
            resultPath, TestContext.Current.CancellationToken);
        AssertPassed(pdfReport, "veraPDF und Schematron auf der gerasterten PDF");

        PdfAnalysisResult reopened = await _analyzer.AnalyzeAsync(
            resultPath, TestContext.Current.CancellationToken);

        // Das Hindernis ist verschwunden, weil es die Schrift nicht mehr gibt.
        Assert.Empty(reopened.UpgradeBlockers);
        Assert.Equal(xml, reopened.ExistingInvoiceXml);
        Assert.Equal("3", reopened.DeclaredPdfAPart);
        Assert.Equal("B", reopened.DeclaredPdfAConformance);

        string extractedPath = Temp(reopened.ExistingInvoiceXml!, ".xml");
        ValidationReport extractedReport = await validator.ValidateAsync(
            extractedPath, TestContext.Current.CancellationToken);
        AssertPassed(extractedReport, "Schematron auf der aus der Rasterdatei geholten XML");

        AssertXmpContents(composition.PdfBytes);
    }

    /// <summary>
    /// Eine eingescannte Seite mit unbenutzter Schriftressource geht den
    /// direkten Weg – und das ist hier **gemessen und nicht angenommen**.
    ///
    /// Die Frage lautet nicht „ist der Font unbenutzt?“, sondern „akzeptiert
    /// veraPDF die daraus erzeugte Datei?“. Die erste Frage beantwortet der
    /// eigene Analysator, und der kann irren; die zweite beantwortet das
    /// Freigabegate. Beantwortete es sie mit Nein, gehörte diese Fixture auf den
    /// Rasterweg – und diese Prüfung wäre rot, statt die Annahme zu decken.
    /// </summary>
    [Fact]
    public async Task EineEingescannteSeiteMitUnbenutzterSchriftBestehtDenDirektenWeg()
    {
        IExternalDocumentValidator validator = _fixture.RequireValidator();

        InvoiceScenario scenario = InvoiceScenarios.ByKey("01-dienstleistung-19");
        InvoiceTotals totals = InvoiceCalculator.Calculate(scenario.Invoice);
        byte[] xml = _writer.Write(scenario.Invoice, totals);

        string sourcePdfPath = Temp(TestPdfFactory.CreateScanOnlyPdf());

        // Der Analysator sieht kein Hindernis: Die Schriftressource zeichnet
        // nichts.
        PdfAnalysisResult vorher = await _analyzer.AnalyzeAsync(
            sourcePdfPath, TestContext.Current.CancellationToken);
        Assert.Empty(vorher.UpgradeBlockers);

        CompositionResult composition = await _composer.ComposeAsync(
            new PdfACompositionRequest(
                SourcePdfPath: sourcePdfPath,
                InvoiceXml: xml,
                Title: $"Rechnung {scenario.Invoice.InvoiceNumber}",
                Author: scenario.Invoice.Seller.Name,
                Subject: $"Rechnung {scenario.Invoice.InvoiceNumber}",
                CreationDate: new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.FromHours(1)),
                Attachment: _writer.Attachment),
            TestContext.Current.CancellationToken);

        Assert.True(composition.Succeeded, Describe(composition.Report));

        string resultPath = Temp(composition.PdfBytes!, ".pdf");
        ValidationReport report = await validator.ValidateAsync(
            resultPath, TestContext.Current.CancellationToken);

        AssertPassed(
            report,
            "veraPDF und Schematron auf der eingescannten Seite mit unbenutzter Schrift. "
            + "Schlägt dies fehl, ist die unbenutzte Schriftressource für PDF/A doch "
            + "erheblich – dann gehört diese Datei auf den Rasterweg und nicht auf den "
            + "direkten");
    }

    /// <summary>
    /// Eine Rechnung mit eingebetteter Schrift und fehlerhafter Zeichenliste
    /// ergibt trotzdem eine gültige Datei.
    ///
    /// Alle übrigen Ausgangsdateien dieser Klasse kommen ohne eingebettete
    /// Schrift aus. Deshalb blieb unbemerkt, dass eine falsche Angabe aus dem
    /// Original bis ins Ergebnis durchgereicht wurde.
    /// </summary>
    [Fact]
    public async Task EineFehlerhafteZeichenlisteDerSchriftGelangtNichtInsErgebnis()
    {
        IExternalDocumentValidator validator = _fixture.RequireValidator();

        InvoiceScenario scenario = InvoiceScenarios.ByKey("01-dienstleistung-19");
        InvoiceTotals totals = InvoiceCalculator.Calculate(scenario.Invoice);

        CompositionResult composition = await _composer.ComposeAsync(
            new PdfACompositionRequest(
                SourcePdfPath: Temp(EmbeddedFontPdf.CreateWithIncompleteCidSet()),
                InvoiceXml: _writer.Write(scenario.Invoice, totals),
                Title: $"Rechnung {scenario.Invoice.InvoiceNumber}",
                Author: scenario.Invoice.Seller.Name,
                Subject: $"Rechnung {scenario.Invoice.InvoiceNumber}",
                CreationDate: new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.FromHours(1)),
                Attachment: _writer.Attachment),
            TestContext.Current.CancellationToken);

        Assert.True(composition.Succeeded, Describe(composition.Report));

        ValidationReport report = await validator.ValidateAsync(
            Temp(composition.PdfBytes!), TestContext.Current.CancellationToken);

        AssertPassed(report, "veraPDF und Schematron auf der Datei mit eingebetteter Schrift");
    }

    /// <summary>
    /// Jede Steuerkategorie, die das Formular anbietet, muss **vom Formular
    /// aus** eine gültige E-Rechnung ergeben (ER-032-TAX-01).
    ///
    /// Die Golden Master belegen das nicht: Sie beginnen bei der fertigen
    /// <see cref="Invoice"/>. Deshalb blieb unbemerkt, dass dem Formular das Feld
    /// für die Begründung fehlte. Die fertige PDF enthält die XML, deshalb
    /// genügt hier ein Validatorlauf je Fall für Schematron und veraPDF.
    /// </summary>
    [Theory]
    [MemberData(nameof(SelectableCategoryCases))]
    public async Task JedeAuswählbareKategorieErgibtVomFormularAusEineGültigeDatei(
        VatCategory category, bool withStandardRateLine)
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(
            category, withStandardRateLine: withStandardRateLine);

        await AssertDraftIsConformant(draft);
    }

    /// <summary>Der typische Kleinunternehmer: keine USt-IdNr., nur Steuer- und Lieferantennummer.</summary>
    [Fact]
    public async Task KleinunternehmerOhneUstIdNrErhältEineGültigeDatei()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.Exempt);
        draft.SellerVatId = string.Empty;
        draft.SellerTaxNumber = "11/222/33333";
        draft.SellerIdentifier = "LIEF-4711";

        await AssertDraftIsConformant(draft);
    }

    /// <summary>ER-070-TAX-01: Eine Gutschrift zu einer innergemeinschaftlichen Lieferung.</summary>
    [Fact]
    public async Task GutschriftZurInnergemeinschaftlichenLieferungIstGültig()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.IntraCommunitySupply);
        draft.Kind = InvoiceKind.CreditNote;
        draft.PrecedingInvoiceNumber = "RE-2026-0099";
        draft.DueDate = null;

        await AssertDraftIsConformant(draft);
    }

    public static TheoryData<VatCategory, bool> SelectableCategoryCases()
    {
        var data = new TheoryData<VatCategory, bool>();

        foreach (VatCategory category in CodeValues.SelectableVatCategories)
        {
            data.Add(category, false);
        }

        data.Add(VatCategory.Exempt, true);
        data.Add(VatCategory.ReverseCharge, true);
        data.Add(VatCategory.IntraCommunitySupply, true);

        return data;
    }

    /// <summary>
    /// Alle Einheiten, die ER-032-DET-01 neu erkennt, aus einer PDF gelesen und
    /// bis zur fertigen Datei geführt. Das Schematron prüft den Code jeder
    /// einzelnen Position, deshalb genügt eine Rechnung für alle.
    /// </summary>
    [Fact]
    public async Task ErkannteMengeneinheitenErgebenEineGültigeDatei()
    {
        (string Unit, string Code)[] units =
        [
            ("Tage", "DAY"), ("Woche", "WEE"), ("Monat", "MON"), ("Min.", "MIN"), ("km", "KMT"),
            ("m²", "MTK"), ("m³", "MTQ"), ("l", "LTR"), ("t", "TNE"), ("psch.", "LS"),
        ];
        string path = Temp(PositionTablePdf.Create(
            net: "1.000,00", tax: "190,00", gross: "1.190,00",
            rows: [.. units.Select(u => new PositionTableRow("Leistung", "1", u.Unit, "100,00", "100,00", "19 %"))]));
        var detector = new InvoiceDataDetector(
            new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
            NullLogger<InvoiceDataDetector>.Instance);

        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.StandardRate);
        draft.Lines.Clear();
        DraftPrefiller.Apply(
            draft, await detector.DetectAsync(path, null, TestContext.Current.CancellationToken));

        Assert.Equal(units.Select(u => u.Code), draft.Lines.Select(l => l.Unit));
        await AssertDraftIsConformant(draft);
    }

    /// <summary>
    /// ER-033-DET-01: Eine Rechnung nach § 19 UStG im Aufbau der älteren
    /// IHK-Musterrechnung, aus der PDF gelesen und bis zur fertigen Datei
    /// geführt. Kategorie, Satz und Begründung stammen aus der Erkennung.
    /// </summary>
    [Fact]
    public async Task ErkannteKleinunternehmerRechnungErgibtEineGültigeDatei()
    {
        InvoiceDraft draft = await DetectIntoDraft(LayoutTablePdf.CreateInvoice(
            ["Rechnung Nr. 2026-10001", "Datum: 15.12.2026"],
            [
                TableColumn.Text("Pos.", 71), TableColumn.Text("Bezeichnung", 114),
                TableColumn.Text("Menge", 319), TableColumn.Money("Einzelpreis/€", 379, 432),
                TableColumn.Money("Gesamt/€", 483, 525),
            ],
            [
                ["1", "Hecke geschnitten und Laub entsorgt", "4,5 Std.", "20,00", "90,00"],
                ["2", "Gartenabfallsäcke", "1 Stk.", "17,00", "17,00"],
            ],
            [("Rechnungsbetrag", "107,00")],
            ["Als Kleinunternehmer im Sinne von § 19 Abs. 1 UStG wird Umsatzsteuer nicht berechnet!"]));

        Assert.Equal(2, draft.Lines.Count);
        Assert.All(draft.Lines, line => Assert.Equal(VatCategory.Exempt, line.VatCategory));
        Assert.Equal(
            "Steuerbefreiung für Kleinunternehmer (§ 19 UStG)",
            Assert.Single(draft.ExemptionReasons).Reason);
        await AssertDraftIsConformant(draft);
    }

    /// <summary>
    /// ER-033-DET-02: Andere Beschriftungen, Artikelnummer zwischen Einheit und
    /// Bezeichnung, „Summe“, „USt“ und „Endsumme“ sowie ein Skontosatz.
    /// </summary>
    [Fact]
    public async Task ErkannteRechnungEinesAnderenProgrammsErgibtEineGültigeDatei()
    {
        InvoiceDraft draft = await DetectIntoDraft(LayoutTablePdf.CreateInvoice(
            ["Beleg-Nr.: RE-2026-0301", "Rechnungsdatum: 15.12.2026", "Leistungsmonat: Dezember 2026"],
            [
                TableColumn.Text("Nr.", 30), TableColumn.Text("Menge", 60), TableColumn.Text("ME", 110),
                TableColumn.Text("Artikelnr.", 150), TableColumn.Text("Artikelbezeichnung", 220),
                TableColumn.Money("Einzelpreis (EUR)", 350, 425), TableColumn.Money("Gesamt (EUR)", 470, 530),
            ],
            [
                ["1", "2", "Std.", "A-100", "Beratung", "100,00", "200,00"],
                ["2", "3", "Stk.", "A-200", "Unterlagen", "20,00", "60,00"],
            ],
            [("Summe", "260,00 €"), ("19 % USt", "49,40 €"), ("Endsumme", "309,40 €")],
            ["Bei Zahlung innerhalb von 10 Tagen abzüglich 2 % Skonto beträgt der Zahlbetrag 303,21 €."]));

        Assert.Equal(["HUR", "C62"], draft.Lines.Select(line => line.Unit));
        await AssertDraftIsConformant(draft);
    }

    /// <summary>ER-034-LIN-01: Ein Rabatt in Prozent, gelesen und bis zur Datei geführt.</summary>
    [Fact]
    public async Task ErkannteRechnungMitRabattErgibtEineGültigeDatei()
    {
        InvoiceDraft draft = await DetectIntoDraft(LayoutTablePdf.CreateInvoice(
            ["Rechnungsnummer: RE-2026-0302", "Rechnungsdatum: 15.12.2026", "Leistungsdatum: 14.12.2026"],
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 65),
                TableColumn.Text("Menge", 200), TableColumn.Text("Einheit", 245),
                TableColumn.Money("Einzelpreis", 310, 360), TableColumn.Text("Rabatt", 400),
                TableColumn.Money("Gesamtpreis", 470, 525),
            ],
            [
                ["1", "Beratung", "3", "Std.", "99,99", "15 %", "254,97"],
                ["2", "Unterlagen", "1", "Stk.", "5,03", "", "5,03"],
            ],
            [("Gesamt Netto", "260,00 EUR"), ("Umsatzsteuer 19 %", "49,40 EUR"), ("Gesamtbetrag", "309,40 EUR")],
            []));

        Assert.Equal(["45,00", ""], draft.Lines.Select(line => line.AllowanceAmount));
        await AssertDraftIsConformant(draft);
    }

    /// <summary>
    /// ER-035-DET-01: Rabatt und Versand auf die ganze Rechnung, gelesen und bis
    /// zur Datei geführt.
    /// </summary>
    [Theory]
    [InlineData("Rabatt", 247.00, "46,93", "293,93")]
    [InlineData("Versand", 265.90, "50,52", "316,42")]
    [InlineData("Rabatt und Versand", 252.90, "48,05", "300,95")]
    [InlineData("Kleinunternehmer", 247.00, "", "247,00")]
    public async Task ErkannterRabattUndVersandErgebenEineGültigeDatei(
        string fall, double netto, string tax, string gross)
    {
        bool smallBusiness = tax.Length == 0;
        string net = netto.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
        InvoiceDraft draft = await DetectIntoDraft(LayoutTablePdf.CreateInvoice(
            ["Rechnungsnummer: RE-2026-0350", "Rechnungsdatum: 15.12.2026", "Leistungsdatum: 14.12.2026"],
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 65),
                TableColumn.Text("Menge", 200), TableColumn.Text("Einheit", 245),
                TableColumn.Money("Einzelpreis", 310, 360), TableColumn.Money("Gesamtpreis", 470, 525),
            ],
            [
                ["1", "Beratung", "2", "Std.", "100,00", "200,00"],
                ["2", "Unterlagen", "3", "Stk.", "20,00", "60,00"],
            ],
            [
                ("Zwischensumme", "260,00 EUR"),
                .. fall == "Versand" ? Array.Empty<(string, string)>() : [("abzgl. 5 % Rabatt", "-13,00 EUR")],
                .. fall.Contains("Versand", StringComparison.Ordinal) ? [("Versandkosten", "5,90 EUR")] : Array.Empty<(string, string)>(),
                .. smallBusiness
                    ? Array.Empty<(string, string)>()
                    : [("Gesamt Netto", net + " EUR"), ("Umsatzsteuer 19 %", tax + " EUR")],
                ("Gesamtbetrag", gross + " EUR"),
            ],
            smallBusiness ? ["Gemäß § 19 UStG wird keine Umsatzsteuer berechnet."] : []));

        Assert.Equal(fall == "Rabatt und Versand" ? 2 : 1, draft.AllowancesAndCharges.Count);
        Assert.Equal((decimal)netto, draft.TryCalculateTotals()?.TaxBasisTotal);
        await AssertDraftIsConformant(draft);
    }

    /// <summary>
    /// ER-035-TOT-01: Bei 7 und 19 Prozent trägt der Anwender den Rabatt je
    /// Steuersatz ein, dazu einen steuerfreien Zuschlag mit Begründung.
    /// </summary>
    [Fact]
    public async Task VonHandVerteilterRabattErgibtEineGültigeDatei()
    {
        InvoiceDraft draft = SelectableCategoryDrafts.For(
            VatCategory.StandardRate, withStandardRateLine: true);
        draft.Lines[1].VatRate = "7";

        foreach ((string amount, string rate) in new[] { ("10,00", "19"), ("5,00", "7") })
        {
            AllowanceChargeDraft item = draft.AddAllowanceCharge(isCharge: false);
            item.Amount = amount;
            item.VatRate = rate;
        }

        AllowanceChargeDraft charge = draft.AddAllowanceCharge(isCharge: true);
        charge.Amount = "5,90";
        charge.Reason = "Versand";
        charge.VatCategory = VatCategory.Exempt;
        draft.UpdateExemptionReasons();
        draft.ExemptionReasons[0].Reason = "Steuerfrei nach § 4 UStG";

        await AssertDraftIsConformant(draft);
    }

    /// <summary>
    /// ER-034-DET-02 und -DET-03: Zwei Gruppen, eine davon über den
    /// Seitenwechsel, mit Bestellnummer bis zur fertigen Datei.
    /// </summary>
    [Fact]
    public async Task ErkannteMehrseitigeRechnungErgibtEineGültigeDatei()
    {
        InvoiceDraft draft = await DetectIntoDraft(TextPdfBuilder.CreatePositionedPages(
            [
                .. Row(40, ("Rechnungsnummer: RE-2026-0303", 30)),
                .. Row(58, ("Rechnungsdatum: 15.12.2026", 30)),
                .. Row(76, ("Leistungsdatum: 14.12.2026", 30)),
                .. Row(94, ("Ihre Bestellnummer: PO-4711", 30)),
                .. Row(130, Header),
                .. Row(150, ("Arbeit", 30)),
                .. Row(168, ("1", 30), ("Beratung", 80), ("2", 220), ("Std.", 265), ("100,00", 340), ("200,00", 455)),
                .. Row(186, ("Summe Arbeit", 30), ("200,00", 455)),
                .. Row(204, ("Material", 30)),
                .. Row(222, ("2", 30), ("Unterlagen", 80), ("3", 220), ("Stk.", 265), ("20,00", 340), ("60,00", 455)),
                .. Row(240, ("Übertrag", 30), ("260,00", 455)),
            ],
            [
                .. Row(60, Header),
                .. Row(80, ("Übertrag", 30), ("260,00", 455)),
                .. Row(98, ("3", 30), ("Ordner", 80), ("4", 220), ("Stk.", 265), ("10,00", 340), ("40,00", 455)),
                .. Row(116, ("Summe Material", 30), ("100,00", 455)),
                .. Row(140, ("Gesamt Netto", 30), ("300,00", 455)),
                .. Row(158, ("Umsatzsteuer 19 %", 30), ("57,00", 455)),
                .. Row(176, ("Gesamtbetrag", 30), ("357,00", 455)),
            ]));

        Assert.Equal(["Beratung", "Unterlagen", "Ordner"], draft.Lines.Select(line => line.Name));
        Assert.Equal("PO-4711", draft.OrderReference);
        draft.BuyerReference = "Kostenstelle 12";
        await AssertDraftIsConformant(draft);
    }

    private static readonly (string Text, double Left)[] Header =
    [
        ("Pos.", 30), ("Bezeichnung", 80), ("Menge", 220),
        ("Einheit", 265), ("Einzelpreis", 340), ("Gesamtpreis", 455),
    ];

    private static IEnumerable<PositionedPdfText> Row(double top, params (string Text, double Left)[] cells)
        => cells.Select(cell => new PositionedPdfText(cell.Text, cell.Left, top));

    private async Task<InvoiceDraft> DetectIntoDraft(byte[] pdf)
    {
        var detector = new InvoiceDataDetector(
            new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
            NullLogger<InvoiceDataDetector>.Instance);

        InvoiceDraft draft = SelectableCategoryDrafts.For(VatCategory.StandardRate);
        draft.Lines.Clear();
        DraftPrefiller.Apply(
            draft,
            await detector.DetectAsync(Temp(pdf), null, TestContext.Current.CancellationToken));

        return draft;
    }

    private async Task AssertDraftIsConformant(InvoiceDraft draft)
    {
        IExternalDocumentValidator validator = _fixture.RequireValidator();

        ValidationReport build = draft.TryBuildInvoice(out Invoice? invoice);
        Assert.False(build.HasErrors, Describe(build));
        Assert.NotNull(invoice);

        InvoiceTotals totals = InvoiceCalculator.Calculate(invoice);
        ValidationReport rules = new En16931RuleValidator().Validate(invoice, totals);
        Assert.False(rules.HasErrors, Describe(rules));

        CompositionResult composition = await _composer.ComposeAsync(
            new PdfACompositionRequest(
                SourcePdfPath: Temp(TestPdfFactory.CreateSimplePdf()),
                InvoiceXml: _writer.Write(invoice, totals),
                Title: "Rechnung",
                Author: invoice.Seller.Name,
                Subject: "Rechnung",
                CreationDate: new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.FromHours(1)),
                Attachment: _writer.Attachment),
            TestContext.Current.CancellationToken);
        Assert.True(composition.Succeeded, Describe(composition.Report));
        Assert.NotNull(composition.PdfBytes);

        AssertPassed(
            await validator.ValidateAsync(
                Temp(composition.PdfBytes), TestContext.Current.CancellationToken),
            "Schematron und veraPDF auf der fertigen PDF");
    }

    /// <summary>
    /// Ein Bericht, der keine einzige Aussage enthält, darf nicht als bestanden
    /// gelten. Dieser Test sichert genau diese Eigenschaft des Adapters ab.
    /// </summary>
    [Fact]
    public async Task ValidatorMeldetFehlerBeiUnlesbaremBericht()
    {
        IExternalDocumentValidator validator = _fixture.RequireValidator();

        // Eine Datei, mit der Mustang nichts anfangen kann.
        string path = Temp(Encoding.UTF8.GetBytes("kein gültiges Dokument"), ".xml");

        ValidationReport report = await validator.ValidateAsync(path, TestContext.Current.CancellationToken);

        Assert.True(
            report.HasErrors,
            "Ein nicht auswertbares Ergebnis muss als Fehler gelten, nicht als Erfolg.");
    }

    /// <summary>
    /// Eine absichtlich verfälschte Datei muss beanstandet werden. Ohne diesen
    /// Nachweis könnte die gesamte Gegenprüfung wirkungslos sein, ohne dass es
    /// auffällt.
    /// </summary>
    [Fact]
    public async Task VerfälschteSummeWirdVomSchematronBeanstandet()
    {
        IExternalDocumentValidator validator = _fixture.RequireValidator();

        InvoiceScenario scenario = InvoiceScenarios.ByKey("01-dienstleistung-19");
        InvoiceTotals totals = InvoiceCalculator.Calculate(scenario.Invoice);
        string xml = Encoding.UTF8.GetString(_writer.Write(scenario.Invoice, totals));

        string broken = xml.Replace(
            "<ram:TaxBasisTotalAmount>950.00</ram:TaxBasisTotalAmount>",
            "<ram:TaxBasisTotalAmount>1.00</ram:TaxBasisTotalAmount>",
            StringComparison.Ordinal);

        Assert.NotEqual(xml, broken);

        string path = Temp(Encoding.UTF8.GetBytes(broken), ".xml");
        ValidationReport report = await validator.ValidateAsync(path, TestContext.Current.CancellationToken);

        Assert.True(report.HasErrors, "Eine falsche Nettosumme muss beanstandet werden.");
    }

    /// <summary>
    /// Prüft die XMP-Angaben direkt in den Bytes der fertigen Datei.
    /// </summary>
    private static void AssertXmpContents(byte[] pdfBytes)
    {
        string text = Encoding.Latin1.GetString(pdfBytes);

        Assert.Contains("<pdfaid:part>3</pdfaid:part>", text, StringComparison.Ordinal);
        Assert.Contains("<pdfaid:conformance>B</pdfaid:conformance>", text, StringComparison.Ordinal);
        Assert.Contains(
            "<fx:DocumentFileName>factur-x.xml</fx:DocumentFileName>", text, StringComparison.Ordinal);
        Assert.Contains("<fx:DocumentType>INVOICE</fx:DocumentType>", text, StringComparison.Ordinal);
        Assert.Contains(
            "<fx:ConformanceLevel>EN 16931</fx:ConformanceLevel>", text, StringComparison.Ordinal);
        Assert.Contains(XmpMetadataBuilder.FacturXNamespace, text, StringComparison.Ordinal);

        // Das Erweiterungsschema muss deklariert sein, sonst ist die Datei
        // trotz korrekter Felder nicht PDF/A-konform.
        Assert.Contains("pdfaExtension:schemas", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verlangt einen bestandenen Bericht. Ein Bericht ohne jede Aussage gilt
    /// ausdrücklich nicht als bestanden.
    /// </summary>
    private static void AssertPassed(ValidationReport report, string step)
    {
        Assert.False(
            report.HasErrors,
            $"{step} fehlgeschlagen: {Describe(report)}");

        Assert.Contains(
            report.Findings,
            f => f.RuleId == "APP-EXT-000" && f.Severity == FindingSeverity.Information);
    }

    public static TheoryData<string> ValidScenarioKeys()
    {
        var data = new TheoryData<string>();

        foreach (InvoiceScenario scenario in InvoiceScenarios.All.Where(s => s.ExpectedToBeValid))
        {
            data.Add(scenario.Key);
        }

        return data;
    }

    private static string Describe(ValidationReport report)
        => report.Findings.Count == 0
            ? "(keine Befunde)"
            : string.Join(
                " | ",
                report.Findings.Select(f => $"{f.Severity} {f.RuleId}: {f.Message} {f.TechnicalDetail}"));

    private string Temp(byte[] content, string extension = ".pdf")
    {
        string path = TestPdfFactory.WriteToTempFile(content, extension);
        _temporaryFiles.Add(path);

        return path;
    }

    public void Dispose()
    {
        foreach (string path in _temporaryFiles)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // Aufräumen darf einen Testlauf nicht scheitern lassen.
            }
        }
    }
}
