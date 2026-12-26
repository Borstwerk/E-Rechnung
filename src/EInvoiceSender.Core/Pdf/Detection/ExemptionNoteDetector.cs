using System.Text.RegularExpressions;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Findet den ausdrücklich genannten Grund, aus dem keine Umsatzsteuer
/// anfällt (ER-033-DET-01, ER-071-DET-01).
///
/// Nur Vorschrift oder feste Bezeichnung zählen. Ein Satz von 0 % oder das
/// Wort „umsatzsteuerfrei“ allein sagt nicht, warum keine Steuer anfällt –
/// und ein geratener Grund wäre eine falsche Rechnung.
/// </summary>
internal static partial class ExemptionNoteDetector
{
    private static readonly (VatCategory Category, Regex Pattern)[] Notes =
    [
        (VatCategory.Exempt, Paragraph19()),
        (VatCategory.IntraCommunitySupply, IntraCommunitySupply()),
        (VatCategory.ReverseCharge, ReverseCharge()),
        (VatCategory.ExportOutsideEu, Export()),
    ];

    /// <summary>
    /// Die Steuerkategorie zum genannten Grund oder <see langword="null"/>,
    /// wenn keiner oder mehrere dastehen.
    ///
    /// § 19 UStG geht vor, weil die Regelung für die ganze Rechnung gilt. Er
    /// zählt aber nur, wenn die Rechnung nirgends Umsatzsteuer nennt.
    /// </summary>
    public static VatCategory? Find(IReadOnlyList<PdfTextLine> lines, DetectedTotals totals)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(totals);

        VatCategory[] found = [.. Notes.Where(note => IsStated(lines, note.Pattern)).Select(note => note.Category)];

        if (found.Contains(VatCategory.Exempt))
        {
            return totals.Tax is null or { Value: 0m } && totals.VatRates.All(rate => rate.Value == 0m)
                ? VatCategory.Exempt
                : null;
        }

        return found is [var only] ? only : null;
    }

    /// <summary>Nennt die Zeile einen der Gründe?</summary>
    public static bool IsNote(string text) => Notes.Any(note => note.Pattern.IsMatch(text));

    /// <summary>Steht der Grund da, ohne dass eine Stelle ihn ausschließt?</summary>
    private static bool IsStated(IReadOnlyList<PdfTextLine> lines, Regex pattern)
    {
        int[] notes = [.. Enumerable.Range(0, lines.Count).Where(index => pattern.IsMatch(lines[index].Text))];

        return notes.Length > 0 && !notes.Any(index => Exclusion().IsMatch(WithNeighbours(lines, index)));
    }

    /// <summary>
    /// Die Zeile mit ihren Nachbarn: Ein umbrochener Satz schließt die
    /// Regelung oft erst in der nächsten Zeile aus.
    /// </summary>
    private static string WithNeighbours(IReadOnlyList<PdfTextLine> lines, int index)
        => string.Join(" ", lines
            .Skip(Math.Max(0, index - 1))
            .Take(index == 0 ? 2 : 3)
            .Select(line => line.Text));

    /// <summary>
    /// § 19 UStG, wahlweise mit Absatz 1. Die übrigen Absätze regeln unter
    /// anderem den Verzicht und sind deshalb kein Hinweis auf die Befreiung.
    /// </summary>
    [GeneratedRegex(
        @"§\s*19(?:\s*\(\s*1\s*\)|\s*,?\s*Abs(?:\.|atz)?\s*1)?(?:\s*,?\s*(?:S\.|Satz)\s*\d)?(?:\s+des)?\s+(?:UStG|Umsatzsteuergesetz(?:es)?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Paragraph19();

    /// <summary>
    /// Zwischen Paragraf und „UStG“ dürfen Absatz und Nummer stehen, aber kein
    /// anderes Gesetz: „§ 6 BGB, Steuern nach UStG“ meint etwas anderes.
    /// </summary>
    private const string OfVatAct =
        @"(?:(?!\b(?:BGB|HGB|AO|EStG|VOB|AGB|Geschäftsbedingungen)\b).){0,60}?\b(?:UStG|Umsatzsteuergesetz(?:es)?)\b";

    /// <summary>§ 4 Nr. 1 mit dem Buchstaben danach, etwa „Nr. 1b“, „Nr. 1 b)“ oder „Nr. 1 Buchst. b“.</summary>
    private const string Paragraph4Number1 =
        @"§\s*4\s*,?\s*(?:Nr\.|Nummer)\s*1\s*(?:Buchst(?:\.|abe)\s*|lit\.\s*)?";

    [GeneratedRegex(
        @"\binnergemeinschaftlichen?\s+Lieferung(?:en)?\b|(?:" + Paragraph4Number1 + @"b\b|§\s*6\s*a\b)" + OfVatAct,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IntraCommunitySupply();

    [GeneratedRegex(
        @"\bSteuerschuldnerschaft\s+des\s+Leistungsempfängers\b|\bReverse[\s-]?Charge\b|§\s*13\s*b\b" + OfVatAct,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReverseCharge();

    [GeneratedRegex(
        @"\bAusfuhrlieferung(?:en)?\b|(?:" + Paragraph4Number1 + @"a\b|§\s*6(?!\d|\s*[a-c]\b))" + OfVatAct,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Export();

    /// <summary>
    /// Formulierungen, die die Regelung ausschließen. „Umsatzsteuer wird nicht
    /// berechnet“ gehört ausdrücklich nicht dazu; das ist der übliche Hinweis.
    /// </summary>
    [GeneratedRegex(
        @"\bkeine\s+anwendung\b|\bnicht\s+(?:mehr\s+)?(?:anwendbar|angewendet|angewandt|anzuwenden|(?:zur|in)\s+anwendung)\b|\bgilt\s+nicht\b|\btrifft\s+nicht\b|\bverzicht|\bkeine?\s+kleinunternehmer|\bnicht\s+(?:als\s+)?kleinunternehmer|\bregelbesteuerung\b|\bkeine?\s+(?:steuerfreien?\s+)?(?:innergemeinschaftlich|ausfuhrlieferung|steuerschuldnerschaft|reverse)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Exclusion();
}
