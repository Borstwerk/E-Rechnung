using System.Globalization;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.App.Presentation;

/// <summary>
/// Deterministische deutsche Darstellung gelesener Rechnungswerte und
/// technischer Befundangaben. Fachwerte und Regelkennungen werden nicht
/// verändert.
/// </summary>
internal static class EInvoiceCheckDisplayFormatter
{
    private static readonly CultureInfo GermanCulture = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Formatiert BT-2 als deutsches Datum ohne Zeitanteil.</summary>
    public static string FormatDate(DateOnly? date)
        => date?.ToString("dd.MM.yyyy", GermanCulture) ?? "–";

    /// <summary>
    /// Formatiert einen gelesenen Rechnungsbetrag mit genau zwei deutschen
    /// Nachkommastellen und der unveränderten Währung der Rechnung.
    /// </summary>
    public static string FormatMoney(decimal? amount, string? currency)
    {
        if (amount is null)
        {
            return "–";
        }

        string number = amount.Value.ToString("N2", GermanCulture);

        return string.IsNullOrWhiteSpace(currency)
            ? number
            : $"{number} {currency.Trim()}";
    }

    /// <summary>
    /// Formatiert BT-3 als Code mit Klartext. Ein unbekannter Code bleibt, wie
    /// er in der Datei steht.
    /// </summary>
    public static string FormatTypeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return "–";
        }

        return int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
               && InvoiceTypeCodes.TryGetName(number, out string? name)
            ? $"{code} – {name}"
            : code;
    }

    /// <summary>
    /// Formatiert BG-3. Mehrere Verweise stehen mit ihren Nummern
    /// nebeneinander; das Datum gehört nur zu einem einzelnen Verweis.
    /// </summary>
    public static string FormatPrecedingInvoice(IReadOnlyList<string>? numbers, DateOnly? date)
        => numbers switch
        {
            null or { Count: 0 } => "–",
            { Count: 1 } when date is not null => $"{numbers[0]} vom {FormatDate(date)}",
            _ => string.Join(", ", numbers),
        };

    /// <summary>
    /// Stellt interne und belegte Normkennungen als nachrangige, verständlich
    /// beschriftete Detailzeile dar, ohne den Befundtext zu wiederholen.
    /// </summary>
    public static string FormatTechnicalDetails(ValidationFinding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        string identifier = string.IsNullOrWhiteSpace(finding.NormRule)
            ? $"Interne Kennung {finding.RuleId}"
            : $"{DescribeNormRule(finding.NormRule)} · interne Kennung {finding.RuleId}";

        return string.IsNullOrWhiteSpace(finding.TechnicalDetail)
            ? $"Technische Details: {identifier}"
            : $"Technische Details: {identifier} · {finding.TechnicalDetail}";
    }

    /// <summary>
    /// Warum sich eine Datei nicht als E-Rechnung lesen ließ. Der erste Fehler ist
    /// der Grund, an dem das Lesen endete.
    /// </summary>
    public static string FormatUnreadable(ValidationReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        string reason = report.Findings.FirstOrDefault(finding => finding.Severity == FindingSeverity.Error)?.Message
                        ?? "Die Datei ließ sich nicht vollständig lesen.";

        return $"{reason} Die Datei wurde nicht verändert.";
    }

    private static string DescribeNormRule(string normRule)
        => normRule switch
        {
            "BR-CO-26" => "EN 16931 – Verkäuferidentifikation (BR-CO-26)",
            _ => $"EN 16931 – Regel {normRule}",
        };
}
