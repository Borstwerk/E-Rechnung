using EInvoiceSender.Core.Batch;

namespace EInvoiceSender.App.ViewModels;

/// <summary>Eine Zeile der Rechnungsliste, wie sie angezeigt wird.</summary>
/// <param name="Pdf">Die PDF, zu der die Zeile gehört.</param>
/// <param name="Name">Nummer und Dateiname.</param>
/// <param name="StateText">Der Stand in Worten.</param>
/// <param name="CanOpen">Lässt sich diese PDF aufrufen?</param>
public sealed record BatchRow(BatchPdf Pdf, string Name, string StateText, bool CanOpen)
{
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
}
