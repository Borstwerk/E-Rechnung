using System.Text.RegularExpressions;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Die gerade gelesene Gruppe einer Positionstabelle: ihre Überschrift und
/// die Summe ihrer Positionen.
///
/// Überschriften und Zwischensummen erzeugen keine Position. Übergangen wird
/// eine solche Zeile nur, wenn ihr Betrag genau zu den gelesenen Positionen
/// passt. Alles andere könnte eine nicht verstandene Position sein.
/// </summary>
internal sealed partial class PositionGroup
{
    private string? _heading;
    private decimal _sum;

    /// <summary>Wurde seit der letzten Zwischensumme eine Position gelesen?</summary>
    public bool HasPositions { get; private set; }

    /// <summary>Steht zu einer Überschrift die Zwischensumme noch aus?</summary>
    public bool IsOpen => _heading is not null;

    public void Add(decimal lineNet)
    {
        _sum += lineNet;
        HasPositions = true;
    }

    /// <summary>
    /// Nimmt eine Überschrift an. Sie steht am Anfang der Tabelle oder direkt
    /// hinter einer Zwischensumme. An jeder anderen Stelle wäre sie nicht von
    /// der Beschreibung der vorigen Position zu unterscheiden.
    /// </summary>
    public bool TryOpen(string text)
    {
        if (HasPositions || IsOpen || Amount().IsMatch(text))
        {
            return false;
        }

        _heading = Normalize(text);

        return true;
    }

    /// <summary>
    /// Schließt die Gruppe, wenn die Zeile ihre Zwischensumme ist: Die
    /// Beschriftung nennt eine Summe oder die Gruppe, und der Betrag stimmt.
    /// </summary>
    public bool TryClose(string text)
    {
        Match match = Subtotal().Match(text.Trim());

        if (!HasPositions
            || !match.Success
            || !DetectionParsers.TryParseGermanDecimal(match.Groups["betrag"].Value, out decimal amount)
            || amount != _sum)
        {
            return false;
        }

        string label = Normalize(match.Groups["text"].Value);

        if (!SumWord().IsMatch(label)
            && (_heading is null || !label.Contains(_heading, StringComparison.Ordinal)))
        {
            return false;
        }

        _heading = null;
        _sum = 0m;
        HasPositions = false;

        return true;
    }

    private static string Normalize(string text) => text.Trim().TrimEnd(':').TrimEnd().ToLowerInvariant();

    [GeneratedRegex(@"\d,\d{2}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Amount();

    [GeneratedRegex(
        @"^(?<text>\D.*?)\s+(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2})(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Subtotal();

    [GeneratedRegex(@"^(?:zwischen|gruppen|teil)?summe\b", RegexOptions.CultureInvariant)]
    private static partial Regex SumWord();
}
