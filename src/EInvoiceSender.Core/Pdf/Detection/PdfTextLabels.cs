namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Zerlegt eine Zeile in Texte, die mit ihrer Beschriftung beginnen.</summary>
internal static class PdfTextLabels
{
    /// <summary>
    /// Die Abschnitte einer Zeile, jeweils auch zusammen mit dem nächsten:
    /// Vorlagen setzen den Wert oft mit Abstand hinter seine Beschriftung.
    /// </summary>
    public static IEnumerable<string> Of(PdfTextLine line)
    {
        for (int index = 0; index < line.Segments.Count; index++)
        {
            string text = line.Segments[index].Text.Trim();

            yield return text;

            if (index + 1 < line.Segments.Count)
            {
                yield return text + " " + line.Segments[index + 1].Text.Trim();
            }
        }
    }
}
