using System.Globalization;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Validation.Rules;

/// <summary>
/// Regeln zu den Rechnungspositionen.
/// </summary>
internal static class InvoiceLineRules
{
    public static void Validate(Invoice invoice, ValidationReportBuilder report)
    {
        if (invoice.Lines.Count == 0)
        {
            report.Error(
                "APP-LIN-001",
                "Die Rechnung enthält keine Positionen. Mindestens eine ist erforderlich.",
                "Lines", normRule: "BR-16");

            return;
        }

        var seenNumbers = new HashSet<int>();

        for (int index = 0; index < invoice.Lines.Count; index++)
        {
            InvoiceLine line = invoice.Lines[index];
            string field = $"Lines[{index}]";
            string label = $"Position {line.Number}";

            if (!seenNumbers.Add(line.Number))
            {
                report.Error(
                    "APP-LIN-002",
                    $"Die Positionsnummer {line.Number} kommt mehrfach vor. "
                    + "Jede Position braucht eine eigene Nummer.",
                    $"{field}.Number", normRule: "BR-21");
            }

            if (string.IsNullOrWhiteSpace(line.Name))
            {
                report.Error(
                    "APP-LIN-003",
                    $"{label} hat keine Bezeichnung.",
                    $"{field}.Name", normRule: "BR-25");
            }

            if (line.Quantity == 0m)
            {
                report.Error(
                    "APP-LIN-004",
                    $"{label} hat die Menge null.",
                    $"{field}.Quantity", normRule: "BR-22");
            }

            // Die Erzeugung wird weiterhin angehalten: Eine Einheit
            // durchzulassen, deren Bedeutung hier niemand geprüft hat, wäre
            // schlimmer als eine abgelehnte Rechnung.
            //
            // Der Befund trägt aber bewusst **keinen** Normverweis mehr.
            // Rec. 20/21 kennt mehrere hundert Codes; welche davon gültig
            // sind, entscheidet diese Anwendung nicht. Ein hier abgelehnter
            // Code kann normgerecht sein – er wird nur nicht unterstützt.
            if (!UnitCodeList.IsSupported(line.Unit.Value))
            {
                report.Error(
                    "APP-LIN-005",
                    $"Die Mengeneinheit '{line.Unit.Value}' in {label} wird von dieser "
                    + "Anwendung nicht unterstützt.",
                    $"{field}.Unit",
                    "Unterstützt sind die Codes der Auswahlliste; über die Gültigkeit nach "
                    + "UN/ECE-Empfehlung 20 und 21 trifft diese Prüfung keine Aussage.");
            }

            if (line.NetUnitPrice < 0m)
            {
                report.Error(
                    "APP-LIN-006",
                    $"Der Einzelpreis in {label} ist negativ. Das Minus gehört bei einer "
                    + "Erstattung an die Menge, nicht an den Preis.",
                    $"{field}.NetUnitPrice", normRule: "BR-27");
            }

            if (line.PriceBaseQuantity <= 0m)
            {
                report.Error(
                    "APP-LIN-007",
                    $"Die Preisbasismenge in {label} muss größer als null sein.",
                    $"{field}.PriceBaseQuantity",
                    $"Gelesen: {SharedRules.Format(line.PriceBaseQuantity)}", "BR-DEC-24");
            }

            if (line.AllowanceAmount < 0m || line.ChargeAmount < 0m)
            {
                report.Error(
                    "APP-LIN-008",
                    $"Rabatt und Zuschlag in {label} müssen als positive Beträge "
                    + "angegeben werden.",
                    $"{field}.AllowanceAmount", normRule: "BR-41");
            }

            decimal lineNet = InvoiceCalculator.CalculateLineNetAmount(line);

            if (lineNet < 0m && line.NetUnitPrice >= 0m && line.Quantity > 0m)
            {
                report.Error(
                    "APP-LIN-009",
                    $"Der Rabatt in {label} ist größer als der Positionsbetrag.",
                    $"{field}.AllowanceAmount",
                    $"Positionsbetrag {SharedRules.Format(lineNet)}");
            }

            if (lineNet > 0m && line.NetUnitPrice >= 0m && line.Quantity < 0m)
            {
                report.Error(
                    "APP-LIN-011",
                    $"Der zurückgenommene Rabatt in {label} ist größer als der Positionsbetrag.",
                    $"{field}.AllowanceAmount",
                    $"Positionsbetrag {SharedRules.Format(lineNet)}");
            }

            VatRateRules.Validate(
                line.VatCategory, line.VatRate, $"{field}.VatRate", label, VatRateRules.ForLine, report);

            DocumentRules.ValidatePeriod(
                line.ServicePeriodStart, line.ServicePeriodEnd,
                "APP-LIN-010", $"{field}.ServicePeriod", $"Der Leistungszeitraum in {label}", report);
        }
    }
}
