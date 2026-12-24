using PdfSharp.Pdf;

namespace EInvoiceSender.Core.Pdf;

/// <summary>
/// Entfernt die Zeichenliste <c>/CIDSet</c> aus den Schriftbeschreibungen
/// eines Dokuments.
///
/// <c>/CIDSet</c> zählt auf, welche Zeichen in einer eingebetteten Schrift
/// stecken. PDF/A-3 schreibt die Angabe nicht vor, verlangt aber, dass sie
/// vollständig ist, wenn sie dasteht (ISO 19005-3, Abschnitt 6.2.11.4.2).
/// Verbreitete PDF-Drucker schreiben sie unvollständig, und das Ergebnis wäre
/// dann keine gültige PDF/A-Datei.
///
/// Weglassen statt berichtigen: Für eine richtige Liste müsste das
/// Schriftprogramm ausgewertet werden. Schrift, Text und Darstellung hängen
/// nicht an der Angabe.
/// </summary>
internal static class CidSetRemover
{
    /// <summary>Entfernt die Angabe aus allen Schriften des Dokuments.</summary>
    public static void RemoveFrom(PdfDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        foreach (PdfObject pdfObject in document.Internals.GetAllObjects())
        {
            RemoveFromItem(pdfObject);
        }
    }

    /// <summary>
    /// Untersucht ein Objekt samt allem, was unmittelbar darin steht.
    /// Verweisen folgt die Suche nicht: Ihr Ziel ist ein eigenes Objekt und
    /// kommt ohnehin an die Reihe.
    /// </summary>
    private static void RemoveFromItem(PdfItem? item)
    {
        switch (item)
        {
            case PdfDictionary dictionary:
                if (dictionary.Elements["/Type"] is PdfName { Value: "/FontDescriptor" })
                {
                    dictionary.Elements.Remove("/CIDSet");
                }

                foreach (PdfItem? value in dictionary.Elements.Values)
                {
                    RemoveFromItem(value);
                }

                break;

            case PdfArray array:
                foreach (PdfItem value in array.Elements)
                {
                    RemoveFromItem(value);
                }

                break;
        }
    }
}
