using EInvoiceSender.Core.Batch;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Eine Zeile der Rechnungsliste, wie sie angezeigt wird.
///
/// Bewusst kein Record: WPF merkt sich die Zeilen für Vorleseprogramme je
/// gleichem Wert. Bliebe der Stand einer PDF gleich, hinge die neue Zeile an
/// der alten, und ihr Knopf wäre dort nicht mehr zu erreichen (ER-060-FIX-02).
/// </summary>
/// <param name="pdf">Die PDF, zu der die Zeile gehört.</param>
/// <param name="name">Nummer und Dateiname.</param>
/// <param name="stateText">Der Stand in Worten.</param>
/// <param name="canOpen">Lässt sich diese PDF aufrufen?</param>
public sealed class BatchRow(BatchPdf pdf, string name, string stateText, bool canOpen)
{
    /// <summary>Die PDF, zu der die Zeile gehört.</summary>
    public BatchPdf Pdf { get; } = pdf;

    /// <summary>Nummer und Dateiname.</summary>
    public string Name { get; } = name;

    /// <summary>Der Stand in Worten.</summary>
    public string StateText { get; } = stateText;

    /// <summary>Lässt sich diese PDF aufrufen?</summary>
    public bool CanOpen { get; } = canOpen;

    /// <summary>Beschriftung von „Aufrufen“ für die Sprachausgabe.</summary>
    public string OpenText => $"{Pdf.FileName} aufrufen";

    /// <summary>Baut alle Zeilen aus dem Stand der Liste.</summary>
    public static IReadOnlyList<BatchRow> From(InvoiceBatch batch)
        =>
        [
            .. batch.Items.Select((pdf, index) => new BatchRow(
                pdf,
                $"{index + 1}. {pdf.FileName}",
                pdf == batch.Current ? $"{pdf.StateText}, gerade geöffnet" : pdf.StateText,
                batch.CanOpen(pdf))),
        ];

    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => $"{Name}, {StateText}";
}
