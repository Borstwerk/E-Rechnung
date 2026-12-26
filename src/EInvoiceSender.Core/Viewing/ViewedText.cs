using System.Globalization;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.Core.Viewing;

/// <summary>
/// Schreibt gelesene Werte so, wie man sie auf Deutsch erwartet. Gerechnet oder
/// gerundet wird nicht. Was sich nicht deuten lässt, bleibt, wie es dasteht.
/// </summary>
internal static class ViewedText
{
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    public static string Date(string text)
        => DateOnly.TryParseExact(
            text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date.ToString("dd.MM.yyyy", German)
            : text;

    /// <summary>Ein Betrag, mindestens mit zwei Nachkommastellen und mit allen, die dastehen.</summary>
    public static string Amount(string text, string? currency)
        => Number(text, "#,##0.00##########################") is { } number
            ? string.IsNullOrWhiteSpace(currency) ? number : $"{number} {currency}"
            : text;

    /// <summary>Eine Menge oder ein Prozentsatz ohne überflüssige Nullen.</summary>
    public static string Quantity(string text) => Number(text, "#,##0.############################") ?? text;

    public static string Percent(string text)
        => Number(text, "#,##0.############################") is { } number ? $"{number} %" : text;

    public static string Country(string code)
        => CountryCodeList.TryGetName(code, out string? name) ? name : code;

    public static string Currency(string code)
        => CurrencyCodeList.TryGetName(code, out string? name) ? $"{code} – {name}" : code;

    public static string Unit(string code)
        => UnitCodeList.TryGetName(code, out string? name) ? $"{code} – {name}" : code;

    public static string InvoiceType(string code)
        => TryCode(code, out int number) && InvoiceTypeCodes.TryGetName(number, out string? name)
            ? $"{code} – {name}"
            : code;

    public static string PaymentMeans(string code)
        => TryCode(code, out int number) && PaymentMeansCodes.TryGetName(number, out string? name)
            ? $"{code} – {name}"
            : code;

    public static string VatCategory(string code)
        => CodeValues.TryParseVatCategory(code, out VatCategory category) && category.ToCode() == code
            ? category.ToDisplayText()
            : code;

    public static string ExemptionCode(string code)
        => VatExemptionReasonCodes.TryGetName(code, out string? name) ? $"{code} – {name}" : code;

    /// <summary>Wonach sich das Steuerdatum richtet. CII und UBL verwenden dafür verschiedene Zahlen.</summary>
    public static string TaxDateCode(string code) => code switch
    {
        "5" or "3" => $"{code} – Rechnungsdatum",
        "29" or "35" => $"{code} – Lieferdatum",
        "72" or "432" => $"{code} – Zahlungsdatum",
        _ => code,
    };

    /// <summary>
    /// Größe einer eingebetteten Anlage. Die Anlage wird dafür nicht entpackt:
    /// Vier Zeichen Base64 stehen für drei Bytes.
    /// </summary>
    public static string AttachmentSize(string base64)
    {
        long characters = base64.LongCount(character => !char.IsWhiteSpace(character) && character != '=');

        return $"{(characters * 3 / 4).ToString("N0", German)} Bytes";
    }

    private static bool TryCode(string code, out int number)
        => int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    private static string? Number(string text, string format)
        => decimal.TryParse(
            text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out decimal value)
            ? value.ToString(format, German)
            : null;
}
