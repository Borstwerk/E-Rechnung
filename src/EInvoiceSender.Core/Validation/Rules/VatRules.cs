using System.Globalization;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Validation.Rules;

/// <summary>
/// Regeln zur Umsatzsteueraufschlüsselung.
/// </summary>
internal static class VatRules
{
    public static void Validate(
        Invoice invoice, InvoiceTotals totals, ValidationReportBuilder report)
    {
        if (totals.VatBreakdown.Count == 0)
        {
            report.Error(
                "APP-VAT-010",
                "Die Rechnung enthält keine Steueraufschlüsselung.",
                "VatBreakdown", normRule: "BR-CO-18");

            return;
        }

        if (totals.VatBreakdown.Any(entry => entry.Category == VatCategory.ReverseCharge)
            && string.IsNullOrWhiteSpace(invoice.Buyer.VatId))
        {
            report.Error(
                "APP-VAT-014",
                "Bei Reverse Charge ist die USt-IdNr. des Rechnungsempfängers erforderlich.",
                "Buyer.VatId", normRule: "BR-AE-02");
        }

        if (totals.VatBreakdown.Any(entry => entry.Category == VatCategory.IntraCommunitySupply))
        {
            ValidateIntraCommunitySupply(invoice, report);
        }

        if (totals.VatBreakdown.Any(entry => entry.Category == VatCategory.ExportOutsideEu)
            && string.IsNullOrWhiteSpace(invoice.Seller.VatId))
        {
            report.Error(
                "APP-VAT-016",
                "Bei einer Ausfuhrlieferung ist die USt-IdNr. des Rechnungsstellers erforderlich.",
                "Seller.VatId", normRule: "BR-G-02");
        }

        foreach (VatBreakdownEntry entry in totals.VatBreakdown)
        {
            string label = $"Steuersatz {SharedRules.Format(entry.Rate)} Prozent, Kategorie {entry.Category.ToCode()}";

            // BR-CO-17: Steuerbetrag = Steuerbasis mal Satz, auf zwei Stellen.
            decimal expected = Amounts.Round(entry.TaxableAmount * entry.Rate / 100m);

            if (entry.TaxAmount != expected)
            {
                report.Error(
                    "APP-VAT-011",
                    $"Der Steuerbetrag für {label} passt nicht zur Steuerbasis.",
                    "VatBreakdown",
                    $"Erwartet {SharedRules.Format(expected)}, berechnet {SharedRules.Format(entry.TaxAmount)}",
                    "BR-CO-17");
            }

            if (!entry.Category.RequiresExemptionReason())
            {
                continue;
            }

            VatExemptionReason? reason = invoice.ExemptionReasons
                .FirstOrDefault(r => r.Category == entry.Category);

            if (reason is null || string.IsNullOrWhiteSpace(reason.Reason))
            {
                report.Error(
                    "APP-VAT-012",
                    $"Das Feld „Begründung für {entry.Category.ToDisplayText()}“ ist leer. "
                    + "Ohne Begründung der Steuerbefreiung ist die Rechnung nicht normgerecht.",
                    "ExemptionReasons",
                    $"Betroffen: {label}", ExemptionReasonRule(entry.Category));
            }
            else if (!string.IsNullOrWhiteSpace(reason.ReasonCode)
                     && !VatExemptionReasonCodes.IsValidOrKnownSubcode(reason.ReasonCode))
            {
                report.Warning(
                    "APP-VAT-013",
                    "Der angegebene Code für die Steuerbefreiung ist nicht bekannt. "
                    + "Der Begründungstext wird trotzdem übernommen.",
                    "ExemptionReasons",
                    $"Code: {reason.ReasonCode}");
            }
        }
    }

    /// <summary>Dieselbe Pflicht steht in der Norm je Kategorie unter eigener Nummer.</summary>
    private static string ExemptionReasonRule(VatCategory category) => category switch
    {
        VatCategory.IntraCommunitySupply => "BR-IC-10",
        _ => $"BR-{category.ToCode()}-10",
    };

    /// <summary>
    /// Pflichtangaben der innergemeinschaftlichen Lieferung, dazu zwei Hinweise
    /// auf Länder, die nicht dazu passen. Ob die Lieferung wirklich steuerfrei
    /// ist, beurteilt die Anwendung nicht; die Hinweise sperren deshalb nichts.
    /// </summary>
    private static void ValidateIntraCommunitySupply(Invoice invoice, ValidationReportBuilder report)
    {
        if (string.IsNullOrWhiteSpace(invoice.Seller.VatId))
        {
            report.Error(
                "APP-VAT-017",
                "Bei einer innergemeinschaftlichen Lieferung ist Ihre USt-IdNr. erforderlich.",
                "Seller.VatId", normRule: "BR-IC-02");
        }

        if (string.IsNullOrWhiteSpace(invoice.Buyer.VatId))
        {
            report.Error(
                "APP-VAT-015",
                "Bei einer innergemeinschaftlichen Lieferung ist die USt-IdNr. "
                + "des Rechnungsempfängers erforderlich.",
                "Buyer.VatId", normRule: "BR-IC-02");
        }

        if (invoice.DeliveryDate is null
            && invoice.BillingPeriodStart is null
            && invoice.BillingPeriodEnd is null)
        {
            report.Error(
                "APP-VAT-018",
                "Bei einer innergemeinschaftlichen Lieferung fehlt das Leistungsdatum "
                + "oder der Leistungszeitraum.",
                "DeliveryDate", normRule: "BR-IC-11");
        }

        // Nordirland zählt beim Warenverkehr zur EU, hat aber das
        // Länderkennzeichen des Vereinigten Königreichs und die Vorsilbe XI.
        string? buyerPrefix = VatIdSyntax.CountryPrefix(invoice.Buyer.VatId);
        bool isNorthernIreland = buyerPrefix == "XI";
        string own = invoice.Seller.Address.Country.Value;

        if (invoice.DeliveryAddress is not { } delivery)
        {
            report.Error(
                "APP-VAT-019",
                "Bei einer innergemeinschaftlichen Lieferung fehlt das Land, in das geliefert wurde.",
                "DeliveryAddress.Country", normRule: "BR-IC-12");
        }
        else if (!IsOtherEuCountry(delivery.Country.Value, own)
                 && !(isNorthernIreland && delivery.Country.Value == "GB"))
        {
            string name = CountryCodeList.TryGetName(delivery.Country.Value, out string? found)
                ? found
                : delivery.Country.Value;

            report.Warning(
                "APP-VAT-020",
                $"Als Lieferland ist {name} "
                + "eingetragen. Eine innergemeinschaftliche Lieferung geht in einen anderen EU-Staat. "
                + "Bitte prüfen Sie das Land und die Steuerkategorie.",
                "DeliveryAddress.Country");
        }

        if (buyerPrefix is not null
            && !isNorthernIreland
            && !IsOtherEuCountry(buyerPrefix == "EL" ? "GR" : buyerPrefix, own))
        {
            report.Warning(
                "APP-VAT-021",
                $"Die USt-IdNr. des Empfängers beginnt mit {buyerPrefix}. Bei einer innergemeinschaftlichen "
                + "Lieferung stammt sie aus einem anderen EU-Staat. Bitte prüfen Sie die Angabe.",
                "Buyer.VatId");
        }
    }

    private static bool IsOtherEuCountry(string country, string own)
        => CountryCodeList.IsEuMember(country)
           && !string.Equals(country, own, StringComparison.OrdinalIgnoreCase);
}
