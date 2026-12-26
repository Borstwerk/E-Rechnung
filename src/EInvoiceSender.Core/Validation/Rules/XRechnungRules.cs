using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Validation.Rules;

/// <summary>
/// Was die XRechnung zusätzlich zu EN 16931 verlangt (BR-DE und die
/// übernommenen Peppol-Regeln), soweit es die erfassbaren Angaben betrifft.
///
/// Gilt nur, wenn eine XRechnung entsteht. Für ZUGFeRD kommt keine Pflicht
/// hinzu. Maßgeblich bleibt das amtliche Regelwerk; dass diese Prüfungen dazu
/// passen, belegen die Tests mit dem KoSIT-Validator.
/// </summary>
internal static class XRechnungRules
{
    public static void Validate(Invoice invoice, ValidationReportBuilder report)
    {
        ValidateSeller(invoice, report);
        ValidateBuyer(invoice, report);
        ValidateDelivery(invoice.DeliveryAddress, report);
        ValidatePayment(invoice.Payment, report);
    }

    private static void ValidateDelivery(PostalAddress? address, ValidationReportBuilder report)
    {
        if (address is null)
        {
            return;
        }

        Require(
            address.PostalCode, "APP-XRE-016",
            "Für eine XRechnung fehlt die Postleitzahl des Lieferorts.",
            "DeliveryAddress.PostalCode", "BR-DE-11", report);
        Require(
            address.City, "APP-XRE-017",
            "Für eine XRechnung fehlt der Lieferort.",
            "DeliveryAddress.City", "BR-DE-10", report);
    }

    private static void ValidateSeller(Invoice invoice, ValidationReportBuilder report)
    {
        SellerParty seller = invoice.Seller;

        Require(
            seller.ContactName, "APP-XRE-001",
            "Für eine XRechnung fehlt Ihr Ansprechpartner. Tragen Sie beim Verkäufer "
            + "einen Namen oder eine Abteilung ein.",
            "Seller.ContactName", "BR-DE-5", report);

        Require(
            seller.ContactPhone, "APP-XRE-002",
            "Für eine XRechnung fehlt Ihre Telefonnummer.",
            "Seller.ContactPhone", "BR-DE-6", report);

        if (!string.IsNullOrWhiteSpace(seller.ContactPhone)
            && seller.ContactPhone.Count(char.IsAsciiDigit) < 3)
        {
            report.Warning(
                "APP-XRE-003",
                "Ihre Telefonnummer hat weniger als drei Ziffern. Bitte prüfen Sie die Eingabe.",
                "Seller.ContactPhone", normRule: "BR-DE-27");
        }

        Require(
            seller.Email, "APP-XRE-004",
            "Für eine XRechnung fehlt Ihre E-Mail-Adresse.",
            "Seller.Email", "BR-DE-7", report);
        Require(
            seller.Address.PostalCode, "APP-XRE-005",
            "Für eine XRechnung fehlt Ihre Postleitzahl.",
            "Seller.Address.PostalCode", "BR-DE-4", report);
        Require(
            seller.Address.City, "APP-XRE-006",
            "Für eine XRechnung fehlt Ihr Ort.",
            "Seller.Address.City", "BR-DE-3", report);

        // Nur „nicht steuerbar“ (O) kommt ohne Steuerkennung des Verkäufers aus.
        bool taxable = invoice.Lines.Any(line => line.VatCategory != VatCategory.OutsideScope)
                       || invoice.AllowancesAndCharges.Any(a => a.VatCategory != VatCategory.OutsideScope);

        if (taxable
            && string.IsNullOrWhiteSpace(seller.VatId)
            && string.IsNullOrWhiteSpace(seller.TaxNumber))
        {
            report.Error(
                "APP-XRE-013",
                "Für eine XRechnung fehlt Ihre USt-IdNr. oder Steuernummer.",
                "Seller.VatId", normRule: "BR-DE-16");
        }
    }

    private static void ValidateBuyer(Invoice invoice, ValidationReportBuilder report)
    {
        BuyerParty buyer = invoice.Buyer;

        Require(
            buyer.Address.PostalCode, "APP-XRE-007",
            "Für eine XRechnung fehlt die Postleitzahl des Empfängers.",
            "Buyer.Address.PostalCode", "BR-DE-9", report);
        Require(
            buyer.Address.City, "APP-XRE-008",
            "Für eine XRechnung fehlt der Ort des Empfängers.",
            "Buyer.Address.City", "BR-DE-8", report);
        Require(
            invoice.BuyerReference, "APP-XRE-011",
            "Für eine XRechnung fehlt die Leitweg-ID. Ihr Auftraggeber nennt sie Ihnen. "
            + "Hat er keine, tragen Sie die Referenz ein, die er in der Rechnung verlangt.",
            "BuyerReference", "BR-DE-15", report);

        if (LeitwegId.HasStructure(invoice.BuyerReference) && !LeitwegId.IsValid(invoice.BuyerReference))
        {
            report.Warning(
                "APP-XRE-012",
                "Die Prüfziffer der Leitweg-ID stimmt nicht. Vermutlich ist ein Zeichen "
                + "vertauscht. Ist es eine andere Referenz, können Sie fortfahren.",
                "BuyerReference",
                "Geprüft wurden die letzten beiden Ziffern nach ISO 7064, Modulo 97-10.");
        }

        if (string.IsNullOrWhiteSpace(buyer.ElectronicAddress) && string.IsNullOrWhiteSpace(buyer.Email))
        {
            report.Error(
                "APP-XRE-010",
                "Für eine XRechnung fehlt die elektronische Adresse des Empfängers. Tragen "
                + "Sie seine E-Mail-Adresse ein. Mit einer gültigen Leitweg-ID geht es auch ohne.",
                "Buyer.Email", normRule: "PEPPOL-EN16931-R010");
        }
        else if (buyer.ElectronicAddressScheme == LeitwegId.ElectronicAddressScheme)
        {
            report.Information(
                "APP-XRE-015",
                "Als elektronische Adresse des Empfängers dient die Leitweg-ID, weil keine "
                + "E-Mail-Adresse eingetragen ist.",
                "Buyer.Email");
        }
    }

    private static void ValidatePayment(PaymentDetails? payment, ValidationReportBuilder report)
    {
        if (payment is null)
        {
            report.Error(
                "APP-XRE-009",
                "Für eine XRechnung fehlt die Bankverbindung. Tragen Sie Ihre IBAN ein.",
                "Payment.BankAccount", normRule: "BR-DE-1");
        }

        // Mit # beginnt in der XRechnung eine maschinenlesbare Skontozeile, die
        // diese Anwendung nicht erzeugt.
        if (payment?.Terms?.Split('\n').Any(line => line.TrimStart().StartsWith('#')) == true)
        {
            report.Error(
                "APP-XRE-014",
                "Die Zahlungsbedingungen dürfen bei einer XRechnung nicht mit # beginnen.",
                "Payment.Terms", normRule: "BR-DE-18");
        }
    }

    private static void Require(
        string? value, string ruleId, string message, string field, string normRule,
        ValidationReportBuilder report)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            report.Error(ruleId, message, field, normRule: normRule);
        }
    }
}
