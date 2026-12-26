namespace EInvoiceSender.Core.Models;

/// <summary>
/// Ordnet die Feldangabe eines Prüfbefunds dem Eingabefeld des Entwurfs zu,
/// damit die Oberfläche dorthin führen kann.
/// </summary>
public static class DraftFieldPaths
{
    private static readonly Dictionary<string, string> Map = new(StringComparer.Ordinal)
    {
        ["InvoiceNumber"] = nameof(InvoiceDraft.InvoiceNumber),
        ["IssueDate"] = nameof(InvoiceDraft.IssueDate),
        ["DueDate"] = nameof(InvoiceDraft.DueDate),
        ["DeliveryDate"] = nameof(InvoiceDraft.DeliveryDate),
        ["DeliveryAddress.Country"] = nameof(InvoiceDraft.DeliveryCountry),
        ["DeliveryAddress.PostalCode"] = nameof(InvoiceDraft.DeliveryPostalCode),
        ["DeliveryAddress.City"] = nameof(InvoiceDraft.DeliveryCity),
        ["BillingPeriod"] = nameof(InvoiceDraft.BillingPeriodStart),
        ["Kind"] = nameof(InvoiceDraft.Kind),
        ["PrecedingInvoice.Number"] = nameof(InvoiceDraft.PrecedingInvoiceNumber),
        ["PrecedingInvoice.IssueDate"] = nameof(InvoiceDraft.PrecedingInvoiceDate),
        ["Currency"] = nameof(InvoiceDraft.Currency),
        ["BuyerReference"] = nameof(InvoiceDraft.BuyerReference),

        ["Seller.Name"] = nameof(InvoiceDraft.SellerName),
        // Fehlende Straße oder fehlender Ort: Die Straße steht zuerst.
        ["Seller.Address"] = nameof(InvoiceDraft.SellerStreet),
        ["Seller.Address.PostalCode"] = nameof(InvoiceDraft.SellerPostalCode),
        ["Seller.Address.City"] = nameof(InvoiceDraft.SellerCity),
        ["Seller.Address.Country"] = nameof(InvoiceDraft.SellerCountry),
        ["Seller.VatId"] = nameof(InvoiceDraft.SellerVatId),
        ["Seller.Email"] = nameof(InvoiceDraft.SellerEmail),
        ["Seller.ContactName"] = nameof(InvoiceDraft.SellerContactName),
        ["Seller.ContactPhone"] = nameof(InvoiceDraft.SellerContactPhone),

        ["Buyer.Name"] = nameof(InvoiceDraft.BuyerName),
        ["Buyer.Address"] = nameof(InvoiceDraft.BuyerStreet),
        ["Buyer.Address.PostalCode"] = nameof(InvoiceDraft.BuyerPostalCode),
        ["Buyer.Address.City"] = nameof(InvoiceDraft.BuyerCity),
        ["Buyer.Address.Country"] = nameof(InvoiceDraft.BuyerCountry),
        ["Buyer.VatId"] = nameof(InvoiceDraft.BuyerVatId),
        ["Buyer.Email"] = nameof(InvoiceDraft.BuyerEmail),

        ["ExemptionReasons"] = nameof(InvoiceDraft.ExemptionReasons),

        ["Payment"] = nameof(InvoiceDraft.BankIban),
        ["Payment.BankAccount"] = nameof(InvoiceDraft.BankIban),
        ["Payment.BankAccount.Iban"] = nameof(InvoiceDraft.BankIban),
        ["Payment.BankAccount.AccountHolder"] = nameof(InvoiceDraft.BankAccountHolder),
        ["Payment.BankAccount.Bic"] = nameof(InvoiceDraft.BankBic),
        ["Payment.Terms"] = nameof(InvoiceDraft.PaymentTerms),
    };

    /// <summary>Die erreichbaren Eingabefelder.</summary>
    public static IReadOnlyCollection<string> Properties { get; } = [.. Map.Values.Distinct()];

    /// <summary>
    /// Das Eingabefeld zu einem Befund, oder <c>null</c>, wenn es kein
    /// einzelnes gibt – etwa bei Positionen und Summen.
    /// </summary>
    public static string? PropertyFor(string? fieldPath)
        => fieldPath is not null && Map.TryGetValue(fieldPath, out string? property) ? property : null;
}
