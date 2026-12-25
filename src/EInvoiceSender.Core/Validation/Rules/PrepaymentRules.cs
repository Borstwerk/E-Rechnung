using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Validation.Rules;

/// <summary>
/// Regeln zu Anzahlungen, die in einer Schlussrechnung abgesetzt werden
/// (§ 14 Abs. 5 Satz 2 UStG). Der Betrag steht in BT-113, die Aufteilung nach
/// Steuersätzen als Text in BT-22.
/// </summary>
internal static class PrepaymentRules
{
    /// <summary>
    /// So weit darf die Steuer vom Rechenwert abweichen. Eine Anzahlungsrechnung
    /// mit mehreren Positionen kann um einige Cent anders gerundet sein.
    /// </summary>
    private const decimal TaxTolerance = 0.05m;

    /// <summary>So heißt eine Zeile in jeder Meldung.</summary>
    internal static string Label(int index) => $"Anzahlung {index + 1}";

    public static void Validate(
        Invoice invoice, InvoiceTotals totals, ValidationReportBuilder report)
    {
        if (invoice.Prepayments.Count == 0)
        {
            return;
        }

        for (int index = 0; index < invoice.Prepayments.Count; index++)
        {
            ValidateEntry(invoice, totals, index, report);
        }

        decimal sum = invoice.Prepayments.Sum(p => p.GrossAmount);

        if (sum != invoice.PaidAmount)
        {
            report.Error(
                "APP-PRE-005",
                "Die Summe der Anzahlungen stimmt nicht mit dem bereits gezahlten Betrag überein.",
                "PaidAmount",
                $"Anzahlungen {SharedRules.Format(sum)}, gezahlt {SharedRules.Format(invoice.PaidAmount)}");
        }
    }

    private static void ValidateEntry(
        Invoice invoice, InvoiceTotals totals, int index, ValidationReportBuilder report)
    {
        Prepayment prepayment = invoice.Prepayments[index];
        string field = $"Prepayments[{index}]";
        string label = Label(index);

        if (prepayment.NetAmount == 0m)
        {
            report.Error("APP-PRE-001", $"{label} hat keinen Betrag.", $"{field}.NetAmount");

            return;
        }

        if (Math.Sign(prepayment.NetAmount) != Math.Sign(totals.GrandTotal) && totals.GrandTotal != 0m)
        {
            report.Error(
                "APP-PRE-002",
                totals.GrandTotal > 0m
                    ? $"{label} hat ein Minus. Tragen Sie den erhaltenen Betrag ohne Minus ein; "
                      + "abgezogen wird er von selbst."
                    : $"{label} hat kein Minus. Bei einer Rechnung mit Minusbeträgen wird auch "
                      + "die Anzahlung mit Minus eingetragen.",
                $"{field}.NetAmount");
        }

        decimal expected = Amounts.Round(prepayment.NetAmount * prepayment.VatRate / 100m);

        if (Math.Abs(prepayment.TaxAmount - expected) > TaxTolerance)
        {
            report.Warning(
                "APP-PRE-003",
                $"Die Steuer in {label} passt nicht zu Betrag und Steuersatz. "
                + "Bitte vergleichen Sie sie mit der Anzahlungsrechnung.",
                $"{field}.TaxAmount",
                $"Angegeben {SharedRules.Format(prepayment.TaxAmount)}, gerechnet {SharedRules.Format(expected)}");
        }

        if (totals.VatBreakdown.All(v => v.Rate != prepayment.VatRate))
        {
            report.Warning(
                "APP-PRE-004",
                $"Den Steuersatz von {label} gibt es in dieser Rechnung sonst nicht. "
                + "Bitte prüfen Sie ihn.",
                $"{field}.VatRate",
                $"Gelesen: {SharedRules.Format(prepayment.VatRate)} %");
        }
    }
}
