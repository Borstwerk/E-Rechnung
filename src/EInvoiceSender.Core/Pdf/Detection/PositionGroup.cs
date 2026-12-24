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
    private decimal _total;

    /// <summary>Wurde seit der letzten Zwischensumme eine Position gelesen?</summary>
    public bool HasPositions { get; private set; }

    /// <summary>Steht zu einer Überschrift die Zwischensumme noch aus?</summary>
    public bool IsOpen => _heading is not null;

    public void Add(decimal lineNet)
    {
        _sum += lineNet;
        _total += lineNet;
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
    /// Wiederholt die Zeile die Überschrift der offenen Gruppe? Nach einem
    /// Seitenwechsel ist das üblich, oft mit dem Zusatz „(Fortsetzung)“.
    /// </summary>
    public bool RepeatsHeading(string text)
        => _heading is not null
           && !Amount().IsMatch(text)
           && Normalize(text).StartsWith(_heading, StringComparison.Ordinal);

    /// <summary>
    /// Schließt die Gruppe, wenn die Zeile ihre Zwischensumme ist: Die
    /// Beschriftung nennt eine Summe oder die Gruppe, und der Betrag stimmt.
    /// </summary>
    public bool TryClose(string text)
    {
        if (!HasPositions || !TryReadSum(text, out string label, out decimal amount) || amount != _sum)
        {
            return false;
        }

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

    /// <summary>Steht in der Zeile ein Übertrag auf die nächste Seite oder von der vorigen?</summary>
    public static bool IsCarry(string text) => Carry().IsMatch(text.Trim());

    /// <summary>Nennt die Zeile genau die Summe aller bisher gelesenen Positionen?</summary>
    public bool IsRunningTotal(string text)
        => TryReadSum(text, out string label, out decimal amount)
           && amount == _total
           && (IsCarry(text) || SumWord().IsMatch(label));

    private static bool TryReadSum(string text, out string label, out decimal amount)
    {
        Match match = Subtotal().Match(text.Trim());
        label = Normalize(match.Groups["text"].Value);
        amount = 0m;

        return match.Success
               && DetectionParsers.TryParseGermanDecimal(match.Groups["betrag"].Value, out amount);
    }

    private static string Normalize(string text) => text.Trim().TrimEnd(':').TrimEnd().ToLowerInvariant();

    [GeneratedRegex(@"\d,\d{2}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Amount();

    [GeneratedRegex(
        @"^(?<text>\D.*?)\s+(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2})(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Subtotal();

    [GeneratedRegex(@"^(?:zwischen|gruppen|teil|seiten)?summe\b", RegexOptions.CultureInvariant)]
    private static partial Regex SumWord();

    [GeneratedRegex(@"^(?:ü|ue)bertrag\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Carry();
}
