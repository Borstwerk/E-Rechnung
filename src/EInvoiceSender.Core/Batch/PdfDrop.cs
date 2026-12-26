using EInvoiceSender.Core.Text;

namespace EInvoiceSender.Core.Batch;

/// <summary>
/// Trennt ausgewählte oder hereingezogene Dateien in PDFs und alles Übrige.
/// </summary>
/// <param name="Pdfs">Die PDFs in der Reihenfolge der Auswahl, jede nur einmal.</param>
/// <param name="Folders">Ausgelassene Ordner.</param>
/// <param name="OtherFiles">Ausgelassene Dateien anderer Art.</param>
public sealed record PdfDrop(IReadOnlyList<string> Pdfs, int Folders, int OtherFiles)
{
    /// <summary>Was ausgelassen wurde, oder ein leerer Text.</summary>
    public string LeftOutText
    {
        get
        {
            string[] parts =
            [
                .. new[]
                {
                    (Count: Folders, Text: Plural.Count(Folders, "Ordner", "Ordner")),
                    (Count: OtherFiles, Text: Plural.Count(OtherFiles, "andere Datei", "andere Dateien")),
                }.Where(part => part.Count > 0).Select(part => part.Text),
            ];

            return parts.Length == 0
                ? string.Empty
                : $"Ausgelassen: {string.Join(" und ", parts)}. Es werden nur PDF-Dateien angenommen.";
        }
    }

    /// <summary>Könnte ein PDF dabei sein? Schnelle Prüfung beim Darüberziehen.</summary>
    public static bool MayContainPdf(IEnumerable<string>? paths) => paths?.Any(HasPdfName) == true;

    /// <summary>Sortiert die Auswahl.</summary>
    public static PdfDrop From(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        ILookup<Kind, string> kinds = paths
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToLookup(path => Directory.Exists(path) ? Kind.Folder : HasPdfName(path) ? Kind.Pdf : Kind.Other);

        return new PdfDrop([.. kinds[Kind.Pdf]], kinds[Kind.Folder].Count(), kinds[Kind.Other].Count());
    }

    private static bool HasPdfName(string path) => path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    private enum Kind
    {
        Pdf,
        Folder,
        Other,
    }
}
