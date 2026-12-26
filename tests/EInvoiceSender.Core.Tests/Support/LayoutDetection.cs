using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf;
using EInvoiceSender.Core.Pdf.Detection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Support;

/// <summary>
/// Grundlage für Tests, die eine synthetische Seite erzeugen und sie durch
/// Textextraktion und Erkennung schicken.
/// </summary>
public abstract class LayoutDetection : IDisposable
{
    private static readonly string[] Intro =
        ["Rechnungsnummer: RE-2026-0301", "Rechnungsdatum: 15.12.2026", "Leistungsdatum: 14.12.2026"];

    private readonly List<string> _temporaryFiles = [];
    private readonly InvoiceDataDetector _detector = new(
        new PdfTextExtractor(NullLogger<PdfTextExtractor>.Instance),
        NullLogger<InvoiceDataDetector>.Instance);

    /// <summary>Liest eine Tabelle mit den üblichen drei Summenzeilen.</summary>
    protected Task<InvoiceDetectionResult> DetectTable(
        IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        string net, string tax, string gross)
        => DetectTable(
            columns, rows,
            [("Gesamt Netto", net), ("Umsatzsteuer 19 %", tax), ("Gesamtbetrag", gross)]);

    /// <summary>Liest eine Tabelle mit frei wählbaren Zeilen im Summenblock.</summary>
    protected Task<InvoiceDetectionResult> DetectTable(
        IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<(string Label, string Amount)> totals,
        IReadOnlyList<string>? notes = null)
        => Detect(LayoutTablePdf.CreateInvoice(Intro, columns, rows, totals, notes ?? []));

    protected async Task<InvoiceDetectionResult> Detect(byte[] pdf)
    {
        string path = TestPdfFactory.WriteToTempFile(pdf);
        _temporaryFiles.Add(path);

        return await _detector.DetectAsync(path, null, TestContext.Current.CancellationToken);
    }

    /// <summary>Wie Schritt 1: erst die eingebaute Erkennung, dann die gemerkten Aufbauten.</summary>
    protected async Task<InvoiceDetectionResult> Detect(byte[] pdf, IReadOnlyList<TableLayout> layouts)
        => _detector.ApplyLayouts(await Detect(pdf), layouts);

    protected static InvoiceDraft Prefilled(InvoiceDetectionResult result)
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, result);

        return draft;
    }

    /// <summary>Rechnet den Entwurf mit Stück als Einheit, wenn die Tabelle keine nennt.</summary>
    protected static InvoiceTotals? Calculate(InvoiceDraft draft)
    {
        foreach (InvoiceLineDraft line in draft.Lines.Where(line => line.Unit.Length == 0))
        {
            line.Unit = "C62";
        }

        return draft.TryCalculateTotals();
    }

    public void Dispose()
    {
        foreach (string path in _temporaryFiles.Where(File.Exists))
        {
            File.Delete(path);
        }

        GC.SuppressFinalize(this);
    }
}
