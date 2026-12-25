using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Validation.Rules;

/// <summary>
/// Regeln zu Storno, Korrektur und Gutschrift. Sie verhindern vor allem, dass
/// aus einer Erstattung unbemerkt eine Forderung wird und umgekehrt.
/// </summary>
internal static class InvoiceKindRules
{
    public static void Validate(
        Invoice invoice, InvoiceTotals totals, ValidationReportBuilder report)
    {
        ValidateReference(invoice, report);
        ValidateDirection(invoice, totals, report);
        ValidateReversedAllowance(invoice, totals, report);
    }

    private static void ValidateReference(Invoice invoice, ValidationReportBuilder report)
    {
        InvoiceKind kind = invoice.Kind;

        if (string.IsNullOrWhiteSpace(invoice.PrecedingInvoice?.Number))
        {
            if (kind is InvoiceKind.Cancellation or InvoiceKind.Replacement)
            {
                // § 31 Abs. 5 UStDV: Die Berichtigung muss sich eindeutig auf
                // die ursprüngliche Rechnung beziehen.
                report.Error(
                    "APP-KND-001",
                    "Die Nummer der ursprünglichen Rechnung fehlt. Eine Korrektur muss sie nennen.",
                    "PrecedingInvoice.Number");
            }
            else if (kind == InvoiceKind.CreditNote)
            {
                report.Warning(
                    "APP-KND-002",
                    "Die Gutschrift nennt keine ursprüngliche Rechnung. Gehört sie zu einer "
                    + "bestimmten Rechnung, tragen Sie deren Nummer ein.",
                    "PrecedingInvoice.Number");
            }

            return;
        }

        if (string.Equals(
                invoice.PrecedingInvoice.Number.Trim(), invoice.InvoiceNumber.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            report.Warning(
                "APP-KND-003",
                "Dieser Beleg hat dieselbe Nummer wie die ursprüngliche Rechnung. "
                + "Bitte prüfen Sie beide Nummern.",
                "PrecedingInvoice.Number");
        }

        if (invoice.PrecedingInvoice.IssueDate is { } date && date > invoice.IssueDate)
        {
            report.Warning(
                "APP-KND-004",
                "Die ursprüngliche Rechnung ist jünger als dieser Beleg. Bitte prüfen Sie beide Daten.",
                "PrecedingInvoice.IssueDate",
                $"Ursprünglich {SharedRules.Format(date)}, dieser Beleg {SharedRules.Format(invoice.IssueDate)}");
        }
    }

    private static void ValidateDirection(
        Invoice invoice, InvoiceTotals totals, ValidationReportBuilder report)
    {
        string gross = $"Brutto {SharedRules.Format(totals.GrandTotal)}";

        if (invoice.Kind == InvoiceKind.CreditNote && totals.GrandTotal < 0m)
        {
            report.Error(
                "APP-KND-005",
                "Eine Gutschrift hat positive Beträge. Minusbeträge würden die Erstattung "
                + "wieder aufheben. Entfernen Sie das Minus, oder wählen Sie „"
                + InvoiceKind.Cancellation.ToDisplayText() + "“.",
                "Kind", gross);
        }

        if (invoice.Kind == InvoiceKind.Replacement && totals.GrandTotal < 0m)
        {
            report.Error(
                "APP-KND-006",
                "Eine korrigierte Rechnung nennt den neuen vollen Betrag. Soll der Kunde Geld "
                + $"zurückbekommen, wählen Sie „{InvoiceKind.Cancellation.ToDisplayText()}“.",
                "Kind", gross);
        }

        if (invoice.Kind == InvoiceKind.Cancellation
            && totals.GrandTotal > 0m
            && !invoice.DemandsAdditionalPayment)
        {
            report.Error(
                "APP-KND-007",
                "Mit positiven Beträgen müsste der Kunde noch etwas zahlen. Bekommt er Geld "
                + $"zurück, wählen Sie „{InvoiceKind.CreditNote.ToDisplayText()}“ oder tragen "
                + "Sie die Mengen mit Minus ein. Soll er nachzahlen, bestätigen Sie das bei "
                + "der Art der Rechnung.",
                "Kind", gross);
        }
    }

    /// <summary>
    /// Ein stornierter Rabatt verkleinert die Erstattung. Als Rabatt erfasst,
    /// vergrößert er sie.
    /// </summary>
    private static void ValidateReversedAllowance(
        Invoice invoice, InvoiceTotals totals, ValidationReportBuilder report)
    {
        if (totals.LineTotal < 0m && invoice.AllowancesAndCharges.Any(a => !a.IsCharge && a.Amount > 0m))
        {
            report.Warning(
                "APP-KND-008",
                "Der Rabatt vergrößert hier die Erstattung. Hatte schon die ursprüngliche "
                + "Rechnung einen Rabatt, erfassen Sie ihn als Zuschlag.",
                "AllowancesAndCharges");
        }
    }
}
