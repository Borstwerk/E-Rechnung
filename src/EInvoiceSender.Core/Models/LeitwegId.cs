using System.Text.RegularExpressions;

namespace EInvoiceSender.Core.Models;

/// <summary>
/// Die Leitweg-ID, mit der eine Behörde ihre Rechnungen zuordnet.
///
/// Aufbau: 2 bis 12 Ziffern, wahlweise ein Mittelteil aus bis zu 30 Buchstaben
/// und Ziffern, dahinter zwei Prüfziffern – jeweils mit Bindestrich getrennt,
/// zum Beispiel <c>04011000-12345-03</c>. Die Prüfziffer folgt ISO 7064,
/// Modulo 97-10, wie bei der IBAN.
/// </summary>
public static partial class LeitwegId
{
    /// <summary>
    /// Schema einer Leitweg-ID als elektronische Adresse des Käufers (BT-49)
    /// nach der EAS-Codeliste.
    /// </summary>
    public const string ElectronicAddressScheme = "0204";

    /// <summary>Hat der Wert den Aufbau einer Leitweg-ID? Die Prüfziffer zählt hier nicht.</summary>
    public static bool HasStructure(string? value)
        => value is not null && Structure().IsMatch(value.Trim());

    /// <summary>
    /// Stimmen Aufbau und Prüfziffer? Das Verfahren vergibt nur 02 bis 98; 00,
    /// 01 und 99 ergäben denselben Rest, sind aber nie richtig.
    /// </summary>
    public static bool IsValid(string? value)
        => HasStructure(value)
           && value!.Trim()[^2..] is not ("00" or "01" or "99")
           && Remainder(value.Trim()) == 1;

    private static int Remainder(string value)
    {
        int remainder = 0;

        foreach (char c in value.ToUpperInvariant())
        {
            if (c == '-')
            {
                continue;
            }

            remainder = char.IsAsciiDigit(c)
                ? ((remainder * 10) + (c - '0')) % 97
                : ((remainder * 100) + (c - 'A' + 10)) % 97;
        }

        return remainder;
    }

    [GeneratedRegex(@"^[0-9]{2,12}(-[A-Za-z0-9]{1,30})?-[0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex Structure();
}
