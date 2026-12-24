using System.Text.RegularExpressions;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Erkennt den ausdrücklichen Hinweis auf die Kleinunternehmerregelung nach
/// § 19 UStG (ER-033-DET-01).
///
/// Nur die genannte Vorschrift zählt. Ein fehlender Steuersatz oder das Wort
/// „umsatzsteuerfrei“ allein sagt nicht, warum keine Steuer anfällt – und
/// eine geratene Befreiung wäre eine falsche Rechnung.
/// </summary>
internal static partial class SmallBusinessNoteDetector
{
    /// <summary>
    /// Beruft sich das Dokument auf § 19 UStG, ohne sich zu widersprechen?
    ///
    /// Ausgewiesene Umsatzsteuer, ein Steuersatz über null oder eine Zeile,
    /// die die Regelung ausschließt, sprechen dagegen.
    /// </summary>
    public static bool Applies(IReadOnlyList<PdfTextLine> lines, DetectedTotals totals)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(totals);

        PdfTextLine[] notes = [.. lines.Where(line => IsNote(line.Text))];

        return notes.Length > 0
               && !notes.Any(line => Exclusion().IsMatch(line.Text))
               && totals.Tax is not { Value: > 0m }
               && totals.VatRates.All(rate => rate.Value == 0m);
    }

    /// <summary>Nennt die Zeile § 19 UStG?</summary>
    public static bool IsNote(string text) => Paragraph19().IsMatch(text);

    /// <summary>
    /// § 19 UStG, wahlweise mit Absatz 1. Die übrigen Absätze regeln unter
    /// anderem den Verzicht und sind deshalb kein Hinweis auf die Befreiung.
    /// </summary>
    [GeneratedRegex(
        @"§\s*19(?:\s*\(\s*1\s*\)|\s*,?\s*Abs(?:\.|atz)?\s*1)?(?:\s*,?\s*(?:S\.|Satz)\s*\d)?(?:\s+des)?\s+(?:UStG|Umsatzsteuergesetz(?:es)?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Paragraph19();

    /// <summary>
    /// Formulierungen, die die Regelung ausschließen. „Umsatzsteuer wird nicht
    /// berechnet“ gehört ausdrücklich nicht dazu; das ist der übliche Hinweis.
    /// </summary>
    [GeneratedRegex(
        @"\bkeine\s+anwendung\b|\bnicht\s+(?:mehr\s+)?(?:anwendbar|angewendet|angewandt|anzuwenden|(?:zur|in)\s+anwendung)\b|\bgilt\s+nicht\b|\btrifft\s+nicht\b|\bverzicht|\bkeine?\s+kleinunternehmer|\bnicht\s+(?:als\s+)?kleinunternehmer|\bregelbesteuerung\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Exclusion();
}
