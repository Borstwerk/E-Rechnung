using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Tests.Support;

/// <summary>
/// Vollständig ausgefüllte Formulare je Steuerkategorie.
///
/// Anders als <see cref="InvoiceScenarios"/> beginnen diese Fälle beim
/// Entwurf. Nur so fällt auf, wenn dem Formular eine Angabe fehlt, die eine
/// angebotene Kategorie braucht. Alle Angaben sind frei erfunden.
/// </summary>
public static class SelectableCategoryDrafts
{
    /// <param name="category">Kategorie der ersten Position.</param>
    /// <param name="reason">Eigene Begründung; ohne Angabe gilt der Vorschlag.</param>
    /// <param name="withStandardRateLine">Zusätzlich eine Position mit 19 Prozent.</param>
    public static InvoiceDraft For(
        VatCategory category, string? reason = null, bool withStandardRateLine = false)
    {
        var draft = new InvoiceDraft
        {
            InvoiceNumber = "RE-2026-0100",
            IssueDate = new DateOnly(2026, 3, 15),
            DueDate = new DateOnly(2026, 3, 29),
            DeliveryDate = new DateOnly(2026, 3, 14),
            SellerName = "Musterbetrieb Beispiel",
            SellerStreet = "Beispielweg 1",
            SellerPostalCode = "10115",
            SellerCity = "Berlin",
            SellerEmail = "rechnung@example.invalid",
            SellerVatId = "DE123456789",
            BuyerName = "Beispielkunde",
            BuyerStreet = "Kundenstraße 7",
            BuyerPostalCode = "20095",
            BuyerCity = "Hamburg",
            BuyerCountry = category switch
            {
                VatCategory.ExportOutsideEu => "CH",
                VatCategory.IntraCommunitySupply => "AT",
                _ => "DE",
            },
            BuyerEmail = "einkauf@example.invalid",
            BuyerVatId = category switch
            {
                VatCategory.ReverseCharge => "DE987654321",
                VatCategory.IntraCommunitySupply => "ATU12345678",
                _ => string.Empty,
            },
            BankAccountHolder = "Musterbetrieb Beispiel",
            BankIban = "DE89370400440532013000",
            PaymentTerms = "Zahlbar innerhalb von 14 Tagen ohne Abzug.",
        };

        AddLine(draft, "Leistung", "100,00", category == VatCategory.StandardRate ? "19" : "0", category);

        if (withStandardRateLine)
        {
            AddLine(draft, "Weitere Leistung", "50,00", "19", VatCategory.StandardRate);
        }

        draft.UpdateExemptionReasons();

        foreach (ExemptionReasonDraft entry in draft.ExemptionReasons)
        {
            entry.Reason = reason ?? entry.Suggestions[0];
        }

        return draft;
    }

    private static void AddLine(
        InvoiceDraft draft, string name, string price, string rate, VatCategory category)
    {
        InvoiceLineDraft line = draft.AddLine();

        line.Name = name;
        line.Quantity = "1";
        line.NetUnitPrice = price;
        line.VatRate = rate;
        line.VatCategory = category;
    }
}
