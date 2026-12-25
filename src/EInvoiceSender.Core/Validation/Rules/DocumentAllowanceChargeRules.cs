using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Validation.Rules;

/// <summary>
/// Regeln zu Rabatt und Zuschlägen auf die ganze Rechnung (BG-20, BG-21).
/// </summary>
internal static class DocumentAllowanceChargeRules
{
    public static void Validate(
        Invoice invoice, InvoiceTotals totals, ValidationReportBuilder report)
    {
        for (int index = 0; index < invoice.AllowancesAndCharges.Count; index++)
        {
            DocumentAllowanceCharge item = invoice.AllowancesAndCharges[index];
            string field = Field(index);
            string label = Label(index);

            // Ohne Normverweis: Die Norm verlangt nur, dass ein Betrag dasteht.
            // Ob Rabatt oder Zuschlag, sagt die Art und nicht das Vorzeichen.
            if (item.Amount <= 0m)
            {
                report.Error(
                    "APP-ACH-001",
                    $"Der Betrag in {label} muss größer als null sein. Ob er abgezogen oder "
                    + "aufgeschlagen wird, legt die Art fest.",
                    $"{field}.Amount",
                    $"Gelesen: {SharedRules.Format(item.Amount)}");
            }

            if (string.IsNullOrWhiteSpace(item.Reason))
            {
                report.Error(
                    "APP-ACH-002",
                    $"In {label} fehlt der Grund, zum Beispiel „Rabatt“ oder „Versand“.",
                    $"{field}.Reason", normRule: item.IsCharge ? "BR-38" : "BR-33");
            }

            VatRateRules.Validate(
                item.VatCategory, item.VatRate, $"{field}.VatRate", label,
                item.IsCharge ? VatRateRules.ForDocumentCharge : VatRateRules.ForDocumentAllowance,
                report);
        }

        ValidateTaxableAmounts(invoice, totals, report);
    }

    /// <summary>
    /// Ein Rabatt darf nicht mehr abziehen, als zu seinem Steuersatz berechnet
    /// wurde. Das trifft auch den Rabatt mit einem Satz, den keine Position hat.
    /// </summary>
    private static void ValidateTaxableAmounts(
        Invoice invoice, InvoiceTotals totals, ValidationReportBuilder report)
    {
        foreach (VatBreakdownEntry entry in totals.VatBreakdown.Where(entry => entry.TaxableAmount < 0m))
        {
            int[] allowances =
            [
                .. invoice.AllowancesAndCharges.Index()
                    .Where(item => !item.Item.IsCharge
                                   && item.Item.Amount > 0m
                                   && item.Item.VatCategory == entry.Category
                                   && item.Item.VatRate == entry.Rate)
                    .Select(item => item.Index),
            ];

            // Ohne die Rabatte schon negativ: Dann liegt es an den Positionen.
            if (allowances.Length == 0
                || entry.TaxableAmount + allowances.Sum(index => invoice.AllowancesAndCharges[index].Amount) < 0m)
            {
                continue;
            }

            report.Error(
                "APP-ACH-003",
                $"Der Rabatt ist größer als der Betrag, der mit {SharedRules.Format(entry.Rate)} Prozent "
                + "besteuert wird. Bitte prüfen Sie Betrag und Steuersatz.",
                $"{Field(allowances[0])}.Amount",
                $"Kategorie {entry.Category.ToCode()}, Steuerbasis {SharedRules.Format(entry.TaxableAmount)}");
        }
    }

    private static string Field(int index) => $"AllowancesAndCharges[{index}]";

    /// <summary>So heißt eine Zeile in den Meldungen, auch beim Einlesen des Formulars.</summary>
    public static string Label(int index) => $"Zeile {index + 1} unter „Rabatt und Zuschläge“";
}
