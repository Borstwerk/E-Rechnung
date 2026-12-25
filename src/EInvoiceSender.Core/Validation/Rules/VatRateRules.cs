using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Validation.Rules;

/// <summary>
/// Passt der Steuersatz zur Steuerkategorie? Gilt gleichermaßen für Positionen
/// und für Rabatt und Zuschläge auf die ganze Rechnung.
/// </summary>
internal static class VatRateRules
{
    /// <summary>Nummer der Normregel für Positionen, etwa BR-S-05.</summary>
    public const string ForLine = "05";

    /// <summary>Nummer der Normregel für Nachlässe auf Dokumentebene.</summary>
    public const string ForDocumentAllowance = "06";

    /// <summary>Nummer der Normregel für Zuschläge auf Dokumentebene.</summary>
    public const string ForDocumentCharge = "07";

    /// <param name="subject">Betroffene Angabe als Satzsubjekt, etwa „Position 3“.</param>
    /// <param name="ruleNumber">Welche der Regeln BR-S-05 bis BR-S-07 gilt.</param>
    public static void Validate(
        VatCategory category, decimal rate, string field, string subject, string ruleNumber,
        ValidationReportBuilder report)
    {
        if (rate < 0m)
        {
            report.Error(
                "APP-VAT-001",
                $"Der Steuersatz in {subject} ist negativ.",
                field, normRule: "BR-CO-17");

            return;
        }

        if (rate > 100m)
        {
            report.Error(
                "APP-VAT-002",
                $"Der Steuersatz in {subject} ist größer als 100 Prozent.",
                field,
                $"Gelesen: {SharedRules.Format(rate)}");

            return;
        }

        if (category.RequiresPositiveRate() && rate <= 0m)
        {
            report.Error(
                "APP-VAT-003",
                $"{subject} ist als regelbesteuert gekennzeichnet, hat aber den Steuersatz null. "
                + "Wählen Sie entweder einen Steuersatz größer null oder eine andere "
                + "Steuerkategorie.",
                field, normRule: $"BR-S-{ruleNumber}");
        }

        if (category == VatCategory.ZeroRated && rate != 0m)
        {
            report.Error(
                "APP-VAT-004",
                $"{subject} ist als nullsatzbesteuert gekennzeichnet, hat aber einen "
                + "Steuersatz größer null.",
                field, normRule: $"BR-Z-{ruleNumber}");
        }

        if (category is VatCategory.Exempt or VatCategory.ReverseCharge
            or VatCategory.IntraCommunitySupply or VatCategory.ExportOutsideEu
            or VatCategory.OutsideScope
            && rate != 0m)
        {
            report.Error(
                "APP-VAT-005",
                $"{subject} ist steuerbefreit, hat aber einen Steuersatz größer null.",
                field,
                $"Kategorie {category.ToCode()}, Satz {SharedRules.Format(rate)}", $"BR-E-{ruleNumber}");
        }
    }
}
