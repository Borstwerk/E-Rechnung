using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// Prüft die Textextraktion.
///
/// Sie ist die Grundlage der gesamten Erkennung: Kommt hier verfälschter oder
/// unvollständiger Text heraus, ist jede nachfolgende Regel wertlos.
/// </summary>
public sealed class PdfTextExtractorTests : IDisposable
{
    private readonly List<string> _temporaryFiles = [];
    private readonly PdfTextExtractor _extractor = new(NullLogger<PdfTextExtractor>.Instance);

    [Fact]
    public async Task TextWirdZeilenweiseGelesen()
    {
        string path = Temp(TextPdfBuilder.Create(FullInvoiceLines()));

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.True(result.HasUsableText);
        Assert.Equal(1, result.PageCount);
        Assert.Contains(result.Lines, l => l.Text.Contains("RE-2026-0815", StringComparison.Ordinal));
        Assert.Contains(result.Lines, l => l.Text.Contains("1.190,00", StringComparison.Ordinal));
    }

    /// <summary>
    /// Ein paar Zeichen aus einem Wasserzeichen oder Seitenzähler machen eine
    /// eingescannte Rechnung nicht auswertbar. Die Untergrenze verhindert, dass
    /// die Erkennung an solchen Bruchstücken herumrät.
    /// </summary>
    [Fact]
    public async Task EinzelneWörterGeltenNochNichtAlsAuswertbar()
    {
        string path = Temp(TextPdfBuilder.Create("Seite 1", "Kopie"));

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.False(result.HasUsableText);
    }

    [Fact]
    public async Task DeutscheUmlauteUndEurozeichenBleibenErhalten()
    {
        string path = Temp(TextPdfBuilder.Create(
            "Fälligkeit: 23.08.2026",
            "Gesamtbetrag 1.190,00 €",
            "Grüße aus Rostock, Übergabe erfolgt"));

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);
        string text = result.FullText;

        Assert.Contains("Fälligkeit", text, StringComparison.Ordinal);
        Assert.Contains("€", text, StringComparison.Ordinal);
        Assert.Contains("Grüße", text, StringComparison.Ordinal);
        Assert.Contains("Übergabe", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WörterEinerZeileBleibenZusammen()
    {
        string path = Temp(TextPdfBuilder.Create(FullInvoiceLines()));

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        // Entscheidend für die Erkennung: Schlüsselwort und Wert müssen in
        // derselben Zeile landen, sonst greift keine Kontextregel.
        Assert.Contains(
            result.Lines,
            l => l.Text.Contains("Rechnungsnummer", StringComparison.Ordinal)
                 && l.Text.Contains("RE-2026-0815", StringComparison.Ordinal));
    }

    /// <summary>
    /// ER-034-DET-01: Ob zwei Wörter zusammengehören, hängt von ihrem Abstand
    /// ab und nicht davon, auf welcher Höhe der Seite sie stehen.
    /// </summary>
    [Fact]
    public async Task LeichterVersatzTrenntEineZeileAufKeinerHöhe()
    {
        for (double top = 100; top < 105; top += 0.25)
        {
            string path = Temp(TextPdfBuilder.CreatePositioned(
            [
                new PositionedPdfText("Einzelpreis", 56, top),
                new PositionedPdfText("Gesamt", 300, top + 2),
            ]));

            PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

            Assert.Equal("Einzelpreis Gesamt", Assert.Single(result.Lines).Text);
        }
    }

    /// <summary>
    /// Unterlängen gehören zur Schrift und nicht zur Lage: „jpg“ steht auf
    /// derselben Grundlinie wie „ABC“.
    /// </summary>
    [Fact]
    public async Task UnterlängenVerschiebenDieZeileNicht()
    {
        string path = Temp(TextPdfBuilder.CreatePositioned(
        [
            new PositionedPdfText("(jpg)", 56, 100), new PositionedPdfText("ABC", 300, 100),
            new PositionedPdfText("(jpg)", 56, 118), new PositionedPdfText("ABC", 300, 118),
        ]));

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(["(jpg) ABC", "(jpg) ABC"], result.Lines.Select(line => line.Text));
        Assert.Equal(18, result.Lines[1].Top - result.Lines[0].Top, 3);
    }

    /// <summary>
    /// Viele kleine Versätze ergeben keine gemeinsame Zeile. Sonst wüchsen
    /// eng gesetzte Zeilen über Zwischenstufen zusammen. Getrennt wird an
    /// der größten Lücke.
    /// </summary>
    [Fact]
    public async Task EineTreppeAusKleinenVersätzenWirdNichtZuEinerZeile()
    {
        string path = Temp(TextPdfBuilder.CreatePositioned(
        [
            new PositionedPdfText("eins", 56, 100), new PositionedPdfText("zwei", 156, 101),
            new PositionedPdfText("drei", 256, 103), new PositionedPdfText("vier", 356, 104),
        ]));

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(["eins zwei", "drei vier"], result.Lines.Select(line => line.Text));
    }

    [Fact]
    public async Task MehrereSeitenWerdenVollständigGelesen()
    {
        var lines = new List<string>();

        for (int i = 1; i <= 120; i++)
        {
            lines.Add($"Zeile {i} mit etwas Text zur Füllung der Seite");
        }

        lines.Add("Gesamtbetrag 4.999,00 EUR");

        string path = Temp(TextPdfBuilder.Create(lines));

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.True(result.PageCount >= 3, $"Erwartet mehrere Seiten, waren {result.PageCount}.");
        Assert.Contains(result.Lines, l => l.Text.Contains("4.999,00", StringComparison.Ordinal));
        Assert.Contains(result.Lines, l => l.PageNumber > 1);
    }

    /// <summary>
    /// Eine eingescannte Rechnung enthält keinen Text. Das ist kein Fehler,
    /// sondern muss als solches gemeldet werden, damit die Oberfläche zur
    /// Handerfassung auffordern kann.
    /// </summary>
    [Fact]
    public async Task PdfOhneTextWirdAlsNichtAuswertbarGemeldet()
    {
        string path = Temp(TestPdfFactory.CreateSimplePdf());

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.False(result.HasUsableText);
    }

    /// <summary>
    /// Die Erkennung ist eine Komfortfunktion. Eine beschädigte Datei darf
    /// keine Ausnahme nach oben durchreichen, sonst bricht der Ablauf ab.
    /// </summary>
    [Fact]
    public async Task BeschädigtePdfLiefertLeeresErgebnisStattAusnahme()
    {
        string path = Temp(TestPdfFactory.CreateDamagedPdf());

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.False(result.HasUsableText);
        Assert.Empty(result.Lines);
    }

    [Fact]
    public async Task KeinPdfLiefertLeeresErgebnisStattAusnahme()
    {
        string path = Temp(TestPdfFactory.CreateNonPdf());

        PdfTextResult result = await _extractor.ExtractAsync(path, TestContext.Current.CancellationToken);

        Assert.False(result.HasUsableText);
    }

    internal static string[] FullInvoiceLines() =>
    [
        "Muster IT GmbH",
        "Musterstraße 10",
        "18055 Rostock",
        "Telefon 0381 1234567",
        "USt-IdNr. DE123456789",
        "",
        "Rechnung an",
        "Beispielkunde AG",
        "Kundenstraße 7",
        "20095 Hamburg",
        "",
        "Rechnungsnummer: RE-2026-0815",
        "Rechnungsdatum: 09.08.2026",
        "Leistungsdatum: 08.08.2026",
        "Fällig am 23.08.2026",
        "",
        "Pos Bezeichnung Menge Einheit Einzelpreis Betrag",
        "1 IT-Beratung 10 Std 100,00 1.000,00",
        "",
        "Nettobetrag 1.000,00 EUR",
        "Umsatzsteuer 19 % 190,00 EUR",
        "Gesamtbetrag 1.190,00 EUR",
        "",
        "IBAN DE89 3704 0044 0532 0130 00",
        "BIC COBADEFFXXX",
    ];

    private string Temp(byte[] content)
    {
        string path = TestPdfFactory.WriteToTempFile(content);
        _temporaryFiles.Add(path);

        return path;
    }

    public void Dispose()
    {
        foreach (string path in _temporaryFiles.Where(File.Exists))
        {
            File.Delete(path);
        }
    }
}
