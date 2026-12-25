using System.Text.RegularExpressions;
using EInvoiceSender.Core.Diagnostics;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Diagnostics;

/// <summary>
/// ER-041-REP-01 – der Text einer Meldung. Er ist öffentlich und darf deshalb
/// nichts aus der Rechnung enthalten.
/// </summary>
public sealed class ProblemReportTests : LayoutDetection
{
    private static readonly TableColumn[] Columns =
    [
        TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
        TableColumn.Text("Menge", 220), TableColumn.Text("Einheit", 265),
        TableColumn.Money("Einzelpreis", 340, 395), TableColumn.Money("Gesamtpreis", 455, 510),
    ];

    [Fact]
    public async Task DerTextNenntAllesWasFürDieFehlersucheNötigIst()
    {
        string text = ProblemReport.Create(new ProblemReportFacts
        {
            ProgramVersion = "0.4.1",
            WindowsVersion = new Version(10, 0, 26300, 0),
            Step = 2,
            Format = EInvoiceFormat.XRechnung,
            Pdf = Preflight(),
            Detection = await Invoice("Beratung", "260,00"),
            MessageIds = ["APP-DOC-006", "APP-PRE-010", "APP-DOC-006"],
        });

        Assert.Contains("Programm: BorstWerk E-Rechnung 0.4.1", text, StringComparison.Ordinal);
        Assert.Contains("Windows: 11 (Build 26300)", text, StringComparison.Ordinal);
        Assert.Contains("Schritt: 2 – Rechnungsdaten erfassen", text, StringComparison.Ordinal);
        Assert.Contains("Ausgabeformat: XRechnung", text, StringComparison.Ordinal);
        Assert.Contains("PDF: 2 Seiten, mit lesbarem Text, Schriften eingebettet, PDF 1.7", text, StringComparison.Ordinal);
        Assert.Matches("(?m)^Erkannt: .*Rechnungsnummer.*Rechnungsdatum", text);
        Assert.Matches("(?m)^Nicht gefunden: .*IBAN", text);
        Assert.Contains("Positionen: erkannt", text, StringComparison.Ordinal);
        Assert.Contains("Meldungen: APP-DOC-006, APP-PRE-010", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Zwei Rechnungen mit gleichem Aufbau und völlig anderem Inhalt müssen
    /// denselben Text ergeben. Damit fällt auch ein Wert auf, an den hier
    /// niemand gedacht hat.
    /// </summary>
    [Fact]
    public async Task DerInhaltDerRechnungÄndertDenTextNicht()
    {
        string first = Report(await Filled(
            "RE-2026-0301", "15.12.2026", "Muster Handwerk GmbH", "Beispielweg 7", "18055 Rostock",
            "DE89370400440532013000", "COBADEFFXXX", "Dachrinne reinigen", "100,00", "200,00", "38,00", "238,00", 14));
        string second = Report(await Filled(
            "77-B-4711", "03.11.2026", "Kanzlei Vorbild GmbH", "Testallee 123", "80331 München",
            "DE02120300000000202051", "BYLADEM1001", "Vertrag geprüft", "345,50", "691,00", "131,29", "822,29", 30));

        Assert.Contains("IBAN", first, StringComparison.Ordinal);
        Assert.Contains("Positionen: erkannt", first, StringComparison.Ordinal);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task KeinWertAusDerRechnungStehtImText()
    {
        string text = Report(await Filled(
            "RE-2026-0301", "15.12.2026", "Muster Handwerk GmbH", "Beispielweg 7", "18055 Rostock",
            "DE89370400440532013000", "COBADEFFXXX", "Dachrinne reinigen", "100,00", "200,00", "38,00", "238,00", 14));

        foreach (string value in new[]
                 {
                     "RE-2026", "15.12", "Muster", "Beispielweg", "18055", "Rostock", "DE89", "3000", "COBADE",
                     "Dachrinne", "100,00", "200", "238", "14 Tage", "19 %", "Zahlbar innerhalb",
                 })
        {
            Assert.DoesNotContain(value, text, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Version und PDF/A-Stufe stehen in der Datei. Dort kann alles Mögliche
    /// eingetragen sein.
    /// </summary>
    [Fact]
    public void AngabenAusDerDateiWerdenNurInErwarteterFormÜbernommen()
    {
        string text = ProblemReport.Create(new ProblemReportFacts
        {
            Pdf = Preflight() with
            {
                FileName = "Rechnung Erika Mustermann.pdf",
                FilePath = @"C:\Users\Erika\Rechnung Erika Mustermann.pdf",
                PdfVersion = "Mustermann 1.7",
                DeclaredPdfALevel = "Mustermann",
                ExistingInvoiceProfile = "urn:mustermann",
            },
            MessageIds = ["Mustermann", "APP-DOC-001 Mustermann", "APP-DOC-002"],
        });

        Assert.DoesNotContain("Mustermann", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Erika", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Meldungen: APP-DOC-002", text, StringComparison.Ordinal);
    }

    [Fact]
    public void EineStörungNenntNurIhreArt()
    {
        string text = ProblemReport.Create(new ProblemReportFacts
        {
            Error = new InvalidOperationException(
                "Muster GmbH", new FileNotFoundException("weg", @"C:\Users\Erika\geheim.pdf")),
        });

        Assert.Contains(
            "Störung: System.InvalidOperationException > System.IO.FileNotFoundException",
            text, StringComparison.Ordinal);
        Assert.DoesNotContain("Muster", text, StringComparison.Ordinal);
        Assert.DoesNotContain("geheim", text, StringComparison.Ordinal);
    }

    [Fact]
    public void OhnePdfBleibtDerTextKurz()
    {
        string text = ProblemReport.Create(new ProblemReportFacts { ProgramVersion = "0.4.1" });

        Assert.Contains("PDF: keine ausgewählt", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Erkannt:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Positionen:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Meldungen:", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ScanWirdAlsPdfOhneTextGenannt()
    {
        string text = ProblemReport.Create(new ProblemReportFacts
        {
            Pdf = Preflight(),
            Detection = InvoiceDetectionResult.WithoutText,
        });

        Assert.Contains("ohne lesbaren Text", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Positionen:", text, StringComparison.Ordinal);
    }

    // -------------------------------------------------- Verworfene Tabellen

    [Fact]
    public async Task OhneTabellenkopf() => AssertRejected("T01", await Table(
        [TableColumn.Text("Foo", 30), TableColumn.Text("Bar", 220)], [["1", "Beratung"]]));

    [Fact]
    public async Task SteuersatzNichtEindeutig() => AssertRejected("T03", await DetectTable(
        Columns, [["1", "Beratung", "1", "Std.", "100,00", "100,00"]], [("Gesamt Netto", "100,00 EUR")]));

    [Fact]
    public async Task PositionsnummerDoppelt() => AssertRejected("T05", await Table(
        Columns,
        [["1", "Beratung", "1", "Std.", "100,00", "100,00"], ["1", "Fahrt", "1", "Stk.", "160,00", "160,00"]]));

    [Fact]
    public async Task ZeileNichtVerstanden() => AssertRejected("T06", await Table(
        Columns, [["1", "Beratung", "1", "Fässer", "260,00", "260,00"]]));

    [Fact]
    public async Task SummenPassenNicht() => AssertRejected("T10", await Table(
        Columns, [["1", "Beratung", "1", "Std.", "100,00", "100,00"]]));

    [Fact]
    public void JederGrundHatEineBeschreibung()
        => Assert.All(
            Enum.GetValues<PositionRejection>().Where(reason => reason != PositionRejection.None),
            reason => Assert.Matches(@"^T\d\d \(.{10,}\)$", ProblemReport.Describe(reason)));

    // --------------------------------------------------------------- Adresse

    [Fact]
    public void DieAdresseEnthältNurVorlageProgrammUndWindowsVersion()
    {
        Uri address = ProjectLinks.BugReport("0.4.1", new Version(10, 0, 26300, 0));

        Assert.Equal(
            "https://github.com/Borstwerk/E-Rechnung/issues/new?template=bug_report.yml&version=0.4.1&windows=Windows%2011",
            address.AbsoluteUri);
    }

    [Theory]
    [InlineData(10, 22000, "Windows 11")]
    [InlineData(10, 19045, "Windows 10")]
    [InlineData(6, 9600, "Andere / unbekannt")]
    public void DieWindowsVersionPasstZurAuswahlImFormular(int major, int build, string expected)
    {
        string address = Uri.UnescapeDataString(
            ProjectLinks.BugReport("0.4.1", new Version(major, 0, build, 0)).AbsoluteUri);

        Assert.EndsWith("&windows=" + expected, address, StringComparison.Ordinal);
        Assert.Contains($"        - {expected}\n", Template("bug_report.yml"), StringComparison.Ordinal);
    }

    [Fact]
    public void EineUngewöhnlicheVersionKannDieAdresseNichtErweitern()
        => Assert.Contains(
            "&version=1%26body%3Dx%20%23&windows=",
            ProjectLinks.BugReport("1&body=x #", new Version(10, 0, 22000, 0)).AbsoluteUri,
            StringComparison.Ordinal);

    [Theory]
    [InlineData("version")]
    [InlineData("windows")]
    [InlineData("program_info")]
    public void DasFormularHatDieBenutztenFelder(string field)
        => Assert.Contains($"    id: {field}\n", Template("bug_report.yml"), StringComparison.Ordinal);

    [Fact]
    public void DieBehördenvorlageFragtNurNachAnnahmeUndAblehnung()
    {
        string template = Template("xrechnung_feedback.yml");

        Assert.Equal(
            ["accepted", "rejection", "privacy"],
            Regex.Matches(template, @"(?m)^    id: (\w+)$").Select(match => match.Groups[1].Value));
        Assert.Contains("keine echte Rechnung", template, StringComparison.Ordinal);
    }

    // ----------------------------------------------------------------- Hilfen

    private static string Template(string name)
        => File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, ".github", "ISSUE_TEMPLATE", name))
            .ReplaceLineEndings("\n");

    private static string Report(InvoiceDetectionResult detection)
        => ProblemReport.Create(new ProblemReportFacts
        {
            ProgramVersion = "0.4.1",
            WindowsVersion = new Version(10, 0, 26300, 0),
            Step = 2,
            Pdf = Preflight(),
            Detection = detection,
        });

    private static void AssertRejected(string code, InvoiceDetectionResult detection)
    {
        Assert.Empty(detection.Lines);
        Assert.Contains($"Positionen: Tabelle nicht übernommen, {code} (", Report(detection), StringComparison.Ordinal);
    }

    private Task<InvoiceDetectionResult> Table(
        IReadOnlyList<TableColumn> columns, IReadOnlyList<IReadOnlyList<string>> rows)
        => DetectTable(columns, rows, "260,00 EUR", "49,40 EUR", "309,40 EUR");

    private Task<InvoiceDetectionResult> Invoice(string name, string amount)
        => Table(Columns, [["1", name, "1", "Std.", amount, amount]]);

    private Task<InvoiceDetectionResult> Filled(
        string number, string date, string company, string street, string city, string iban, string bic,
        string item, string price, string net, string tax, string gross, int days)
        => Detect(LayoutTablePdf.CreateInvoice(
            [
                company, street, city, "USt-IdNr.: DE136695976", $"Rechnungsnummer: {number}", $"Rechnungsdatum: {date}",
            ],
            Columns,
            [["1", item, "2", "Std.", price, net]],
            [("Gesamt Netto", net), ("Umsatzsteuer 19 %", tax), ("Gesamtbetrag", gross)],
            [$"Zahlbar innerhalb von {days} Tagen", $"IBAN: {iban}", $"BIC: {bic}"]));

    private static PdfPreflightReport Preflight() => new(
        PreflightVerdict.Suitable, PdfProcessingRoute.Direct, @"C:\Rechnungen\a.pdf", "a.pdf", 1024,
        IsReadable: true, IsEncrypted: false, IsDamaged: false, HasDigitalSignature: false, AllFontsEmbedded: true,
        HasActiveContent: false, PdfVersion: "1.7", PageCount: 2, EmbeddedFiles: [], ExistingInvoiceProfile: null,
        HasXmpMetadata: false, DeclaredPdfALevel: null, Findings: ValidationReport.Empty);
}
