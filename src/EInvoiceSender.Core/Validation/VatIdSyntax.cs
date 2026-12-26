namespace EInvoiceSender.Core.Validation;

/// <summary>
/// Kleine Zusatzprüfung für das Länderpräfix einer USt-IdNr.
///
/// Die allgemeine Formprüfung bleibt unverändert in <c>SharedRules</c>, damit
/// BUY-02 das bestehende Seller-Verhalten nicht nebenbei verschärft. Diese
/// Hilfe prüft ausschließlich, ob die ersten beiden Buchstaben ein zulässiges
/// Ausgabeland bezeichnen. <c>EL</c> ist die von EN 16931 ausdrücklich
/// zugelassene griechische Sonderform zum ISO-Code <c>GR</c>, <c>XI</c> steht
/// für Nordirland. Beide lässt auch das amtliche Regelwerk zu (BR-CO-09).
/// </summary>
public static class VatIdSyntax
{
    public static bool HasKnownCountryPrefix(string? value)
    {
        return CountryPrefix(value) is { } prefix
               && (prefix is "EL" or "XI" || CountryCodeList.IsValid(prefix));
    }

    /// <summary>Die beiden Buchstaben am Anfang, groß geschrieben, oder <c>null</c>.</summary>
    internal static string? CountryPrefix(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string compact = value.Replace(" ", string.Empty, StringComparison.Ordinal).Trim();

        if (compact.Length < 2
            || !char.IsAsciiLetter(compact[0])
            || !char.IsAsciiLetter(compact[1]))
        {
            return null;
        }

        return compact[..2].ToUpperInvariant();
    }
}
