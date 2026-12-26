using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using EInvoiceSender.Core.Zugferd;

namespace EInvoiceSender.Core.Viewing;

/// <summary>
/// Liest eine Rechnung oder Gutschrift in UBL zum Ansehen (ER-070-LES-02). Die
/// Zuordnung folgt der Norm EN 16931-3-2. Erzeugt wird UBL nicht.
/// </summary>
internal static partial class UblInvoiceViewReader
{
    private const string NsPrefix = "urn:oasis:names:specification:ubl:schema:xsd:";
    private const string Seller = "cac:AccountingSupplierParty/cac:Party/";
    private const string Buyer = "cac:AccountingCustomerParty/cac:Party/";
    private const string Payee = "cac:PayeeParty/";
    private const string Representative = "cac:TaxRepresentativeParty/";
    private const string Sums = "cac:LegalMonetaryTotal/";

    /// <summary>Die Gläubiger-ID steht in UBL als Kennung des Verkäufers oder Zahlungsempfängers.</summary>
    private const string OwnId = "cac:PartyIdentification/cbc:ID[not(@schemeID='SEPA')]";
    private const string CreditorId = "cac:PartyIdentification/cbc:ID[@schemeID='SEPA']";
    private const string VatNumber = "cac:PartyTaxScheme[cac:TaxScheme/cbc:ID='VAT']/cbc:CompanyID";

    private static readonly TermPath[] DocumentPaths =
    [
        new("BT-24", "cbc:CustomizationID"),
        new("BT-23", "cbc:ProfileID"),
        new("BT-1", "cbc:ID"),
        new("BT-2", "cbc:IssueDate"),
        new("BT-3", "cbc:InvoiceTypeCode | cbc:CreditNoteTypeCode"),
        new("BT-5", "cbc:DocumentCurrencyCode"),
        new("BT-6", "cbc:TaxCurrencyCode"),
        new("BT-7", "cbc:TaxPointDate"),
        new("BT-8", "cac:InvoicePeriod/cbc:DescriptionCode"),
        new("BT-9", "cbc:DueDate | cac:PaymentMeans/cbc:PaymentDueDate"),
        new("BT-10", "cbc:BuyerReference"),
        new("BT-11", "cac:ProjectReference/cbc:ID"),
        new("BT-12", "cac:ContractDocumentReference/cbc:ID"),
        new("BT-13", "cac:OrderReference/cbc:ID"),
        new("BT-14", "cac:OrderReference/cbc:SalesOrderID"),
        new("BT-15", "cac:ReceiptDocumentReference/cbc:ID"),
        new("BT-16", "cac:DespatchDocumentReference/cbc:ID"),
        new("BT-17", "cac:OriginatorDocumentReference/cbc:ID"),
        new("BT-18", "cac:AdditionalDocumentReference[cbc:DocumentTypeCode='130']/cbc:ID"),
        new("BT-19", "cbc:AccountingCost"),
        new("BT-20", "cac:PaymentTerms/cbc:Note"),
        new("BT-72", "cac:Delivery/cbc:ActualDeliveryDate"),
        new("BT-73", "cac:InvoicePeriod/cbc:StartDate"),
        new("BT-74", "cac:InvoicePeriod/cbc:EndDate"),
        new("BT-83", "cac:PaymentMeans/cbc:PaymentID"),
        new("BT-89", "cac:PaymentMeans/cac:PaymentMandate/cbc:ID"),
        new("BT-90", Seller + CreditorId),
        new("BT-90", Payee + CreditorId),

        new("BT-106", Sums + "cbc:LineExtensionAmount"),
        new("BT-107", Sums + "cbc:AllowanceTotalAmount"),
        new("BT-108", Sums + "cbc:ChargeTotalAmount"),
        new("BT-109", Sums + "cbc:TaxExclusiveAmount"),
        new("BT-110", "cac:TaxTotal/cbc:TaxAmount[not(@currencyID) or @currencyID=../../cbc:DocumentCurrencyCode]"),
        new("BT-111", "cac:TaxTotal/cbc:TaxAmount[@currencyID!=../../cbc:DocumentCurrencyCode]"),
        new("BT-112", Sums + "cbc:TaxInclusiveAmount"),
        new("BT-113", Sums + "cbc:PrepaidAmount"),
        new("BT-114", Sums + "cbc:PayableRoundingAmount"),
        new("BT-115", Sums + "cbc:PayableAmount"),

        .. Party(
            Seller, "BT-27", "BT-28", "BT-29", "BT-30", "BT-31", "BT-34",
            "BT-35", "BT-36", "BT-162", "BT-37", "BT-38", "BT-39", "BT-40", "BT-41", "BT-42", "BT-43"),
        new("BT-32", Seller + "cac:PartyTaxScheme[not(cac:TaxScheme/cbc:ID='VAT')]/cbc:CompanyID"),
        new("BT-33", Seller + "cac:PartyLegalEntity/cbc:CompanyLegalForm"),

        .. Party(
            Buyer, "BT-44", "BT-45", "BT-46", "BT-47", "BT-48", "BT-49",
            "BT-50", "BT-51", "BT-163", "BT-52", "BT-53", "BT-54", "BT-55", "BT-56", "BT-57", "BT-58"),

        new("BT-59", Payee + "cac:PartyName/cbc:Name"),
        new("BT-60", Payee + OwnId),
        new("BT-61", Payee + "cac:PartyLegalEntity/cbc:CompanyID"),

        new("BT-62", Representative + "cac:PartyName/cbc:Name"),
        new("BT-63", Representative + VatNumber),
        .. Address(
            Representative + "cac:PostalAddress/",
            "BT-64", "BT-65", "BT-164", "BT-66", "BT-67", "BT-68", "BT-69"),

        new("BT-70", "cac:Delivery/cac:DeliveryParty/cac:PartyName/cbc:Name"),
        new("BT-71", "cac:Delivery/cac:DeliveryLocation/cbc:ID"),
        .. Address(
            "cac:Delivery/cac:DeliveryLocation/cac:Address/",
            "BT-75", "BT-76", "BT-165", "BT-77", "BT-78", "BT-79", "BT-80"),
    ];

    private static readonly TermPath[] PrecedingPaths = [new("BT-25", "cbc:ID"), new("BT-26", "cbc:IssueDate")];

    private static readonly TermPath[] PaymentPaths =
    [
        new("BT-81", "cbc:PaymentMeansCode"),
        new("BT-82", "cbc:PaymentMeansCode/@name"),
        new("BT-84", "cac:PayeeFinancialAccount/cbc:ID"),
        new("BT-85", "cac:PayeeFinancialAccount/cbc:Name"),
        new("BT-86", "cac:PayeeFinancialAccount/cac:FinancialInstitutionBranch/cbc:ID"),
        new("BT-87", "cac:CardAccount/cbc:PrimaryAccountNumberID"),
        new("BT-88", "cac:CardAccount/cbc:HolderName"),
        new("BT-91", "cac:PaymentMandate/cac:PayerFinancialAccount/cbc:ID"),
    ];

    private static readonly TermPath[] ChargePaths =
    [
        new("CHARGE", "cbc:ChargeIndicator"),
        new("BT-92", "cbc:Amount"),
        new("BT-93", "cbc:BaseAmount"),
        new("BT-94", "cbc:MultiplierFactorNumeric"),
        new("BT-95", "cac:TaxCategory/cbc:ID"),
        new("BT-96", "cac:TaxCategory/cbc:Percent"),
        new("BT-97", "cbc:AllowanceChargeReason"),
        new("BT-98", "cbc:AllowanceChargeReasonCode"),
    ];

    private static readonly TermPath[] TaxPaths =
    [
        new("BT-116", "cbc:TaxableAmount"),
        new("BT-117", "cbc:TaxAmount"),
        new("BT-118", "cac:TaxCategory/cbc:ID"),
        new("BT-119", "cac:TaxCategory/cbc:Percent"),
        new("BT-120", "cac:TaxCategory/cbc:TaxExemptionReason"),
        new("BT-121", "cac:TaxCategory/cbc:TaxExemptionReasonCode"),
    ];

    private static readonly TermPath[] AttachmentPaths =
    [
        new("BT-122", "cbc:ID"),
        new("BT-123", "cbc:DocumentDescription"),
        new("BT-124", "cac:Attachment/cac:ExternalReference/cbc:URI"),
        new("BT-125", "cac:Attachment/cbc:EmbeddedDocumentBinaryObject"),
        new("BT-125-1", "cac:Attachment/cbc:EmbeddedDocumentBinaryObject/@mimeCode"),
        new("BT-125-2", "cac:Attachment/cbc:EmbeddedDocumentBinaryObject/@filename"),
    ];

    private static readonly TermPath[] LinePaths =
    [
        new("BT-126", "cbc:ID"),
        new("BT-127", "cbc:Note"),
        new("BT-128", "cac:DocumentReference[cbc:DocumentTypeCode='130']/cbc:ID"),
        new("BT-129", "cbc:InvoicedQuantity | cbc:CreditedQuantity"),
        new("BT-130", "cbc:InvoicedQuantity/@unitCode | cbc:CreditedQuantity/@unitCode"),
        new("BT-131", "cbc:LineExtensionAmount"),
        new("BT-132", "cac:OrderLineReference/cbc:LineID"),
        new("BT-133", "cbc:AccountingCost"),
        new("BT-134", "cac:InvoicePeriod/cbc:StartDate"),
        new("BT-135", "cac:InvoicePeriod/cbc:EndDate"),
        new("BT-146", "cac:Price/cbc:PriceAmount"),
        new("BT-147", "cac:Price/cac:AllowanceCharge/cbc:Amount"),
        new("BT-148", "cac:Price/cac:AllowanceCharge/cbc:BaseAmount"),
        new("BT-149", "cac:Price/cbc:BaseQuantity"),
        new("BT-150", "cac:Price/cbc:BaseQuantity/@unitCode"),
        new("BT-151", "cac:Item/cac:ClassifiedTaxCategory/cbc:ID"),
        new("BT-152", "cac:Item/cac:ClassifiedTaxCategory/cbc:Percent"),
        new("BT-153", "cac:Item/cbc:Name"),
        new("BT-154", "cac:Item/cbc:Description"),
        new("BT-155", "cac:Item/cac:SellersItemIdentification/cbc:ID"),
        new("BT-156", "cac:Item/cac:BuyersItemIdentification/cbc:ID"),
        new("BT-157", "cac:Item/cac:StandardItemIdentification/cbc:ID"),
        new("BT-158", "cac:Item/cac:CommodityClassification/cbc:ItemClassificationCode"),
        new("BT-158-2", "cac:Item/cac:CommodityClassification/cbc:ItemClassificationCode/@listVersionID"),
        new("BT-159", "cac:Item/cac:OriginCountry/cbc:IdentificationCode"),
    ];

    private static readonly TermPath[] AttributePaths = [new("BT-160", "cbc:Name"), new("BT-161", "cbc:Value")];

    /// <summary>Trägt das Dokument die Wurzel einer UBL-Rechnung oder -Gutschrift?</summary>
    private static bool IsUbl(XElement root)
        => root.Name.LocalName is "Invoice" or "CreditNote"
           && root.Name.NamespaceName == $"{NsPrefix}{root.Name.LocalName}-2";

    /// <summary>
    /// Liest das Dokument. <see langword="null"/>, wenn es kein UBL ist oder,
    /// wie bei CII, weder Profil noch Rechnungsnummer trägt.
    /// </summary>
    public static ViewedInvoice? Read(XElement? root)
    {
        if (root is null || !IsUbl(root))
        {
            return null;
        }

        var namespaces = new XmlNamespaceManager(new NameTable());
        namespaces.AddNamespace("cac", NsPrefix + "CommonAggregateComponents-2");
        namespaces.AddNamespace("cbc", NsPrefix + "CommonBasicComponents-2");

        var reader = new XmlTermReader(root, namespaces);

        // Eine Gutschrift nennt das Projekt an anderer Stelle: Dort gibt es
        // kein eigenes Element, sondern nur die Unterlage mit der Nummer 50.
        bool creditNote = root.Name.LocalName == "CreditNote";
        IEnumerable<TermPath> documentPaths = creditNote
            ? DocumentPaths.Append(new("BT-11", "cac:AdditionalDocumentReference[cbc:DocumentTypeCode='50']/cbc:ID"))
            : DocumentPaths;

        reader.Ignore("cbc:UBLVersionID", "2.1");
        reader.Ignore("//cac:TaxScheme/cbc:ID", "VAT");
        reader.Ignore(Seller + "cac:PartyTaxScheme/cac:TaxScheme/cbc:ID", "FC");
        reader.Ignore("cac:AdditionalDocumentReference/cbc:DocumentTypeCode", creditNote ? ["130", "50", "916"] : ["130", "916"]);
        reader.Ignore("*/cac:DocumentReference/cbc:DocumentTypeCode", "130");
        reader.Ignore("*/cac:Price/cac:AllowanceCharge/cbc:ChargeIndicator", "false", "0");

        var invoice = new ViewedInvoice
        {
            Document = reader.Group(root, documentPaths),
            Notes = [.. reader.Groups(root, ".", [new("BT-22", "cbc:Note")])
                .SelectMany(group => group.Values).Select(ReadNote)],
            PrecedingInvoices = reader.Groups(root, "cac:BillingReference/cac:InvoiceDocumentReference", PrecedingPaths),
            Payments = reader.Groups(root, "cac:PaymentMeans", PaymentPaths),
            Charges = reader.Groups(root, "cac:AllowanceCharge", ChargePaths),
            Taxes = reader.Groups(root, "cac:TaxTotal/cac:TaxSubtotal", TaxPaths),
            Attachments = reader.Groups(
                root,
                "cac:AdditionalDocumentReference[not(cbc:DocumentTypeCode='130'"
                + (creditNote ? " or cbc:DocumentTypeCode='50'" : "") + ")]",
                AttachmentPaths),
            Lines =
            [
                .. reader.Elements(root, creditNote ? "cac:CreditNoteLine" : "cac:InvoiceLine")
                    .Select(line => ReadLine(reader, line)),
            ],
            Unread = reader.Unread(),
        };

        return invoice.Document.First("BT-24") is null && invoice.Document.First("BT-1") is null ? null : invoice;
    }

    /// <summary>
    /// Die Kerndaten für die technischen Angaben. Sie kommen aus dem schon
    /// Gelesenen, damit beide Seiten des Fensters dasselbe sagen.
    /// </summary>
    public static CiiInvoiceSummary Summarize(ViewedInvoice invoice)
    {
        ViewedGroup d = invoice.Document;

        return new CiiInvoiceSummary(
            ProfileId: d.First("BT-24"),
            InvoiceNumber: d.First("BT-1"),
            IssueDate: Date(d.First("BT-2")),
            TypeCode: d.First("BT-3"),
            Currency: d.First("BT-5"),
            SellerIdentifier: d.First("BT-29"),
            LineTotal: Amount("BT-106"),
            TaxBasisTotal: Amount("BT-109"),
            TaxTotal: Amount("BT-110"),
            GrandTotal: Amount("BT-112"),
            DuePayableAmount: Amount("BT-115"),
            LineCount: invoice.Lines.Count,
            PrecedingInvoiceNumbers: [.. invoice.PrecedingInvoices.Select(p => p.First("BT-25")).OfType<string>()],
            PrecedingInvoiceDate: Date(invoice.PrecedingInvoices is [var first, ..] ? first.First("BT-26") : null),
            PaidAmount: Amount("BT-113"));

        decimal? Amount(string term) => decimal.TryParse(
            d.First(term), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out decimal value)
            ? value
            : null;

        static DateOnly? Date(string? text) => DateOnly.TryParseExact(
            text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date
            : null;
    }

    private static ViewedLine ReadLine(XmlTermReader reader, XElement line)
    {
        ViewedGroup details = reader.Group(line, LinePaths);
        IEnumerable<ViewedValue> attributes = reader.Groups(line, "cac:Item/cac:AdditionalItemProperty", AttributePaths)
            .SelectMany(group => group.Values);

        return new ViewedLine(
            new ViewedGroup([.. details.Values, .. attributes]),
            reader.Groups(line, "cac:AllowanceCharge", ChargePaths));
    }

    /// <summary>UBL kennt kein Feld für das Kennzeichen einer Bemerkung; es steht als <c>#AAK#</c> davor.</summary>
    private static ViewedGroup ReadNote(ViewedValue note)
        => SubjectPattern().Match(note.Text) is { Success: true } match
            ? new([
                new ViewedValue("BT-21", match.Groups["code"].Value),
                new ViewedValue("BT-22", match.Groups["text"].Value.Trim()),
            ])
            : new([note]);

    [GeneratedRegex(@"\A#(?<code>[A-Z]{3})#(?<text>.*\S.*)\z", RegexOptions.Singleline)]
    private static partial Regex SubjectPattern();

    private static TermPath[] Party(
        string path, string name, string tradingName, string id, string legalId, string vatId, string address,
        string street, string addition, string secondAddition, string city, string postalCode, string region,
        string country, string contact, string phone, string email) =>
    [
        new(name, path + "cac:PartyLegalEntity/cbc:RegistrationName"),
        new(tradingName, path + "cac:PartyName/cbc:Name"),
        new(id, path + OwnId),
        new(legalId, path + "cac:PartyLegalEntity/cbc:CompanyID"),
        new(vatId, path + VatNumber),
        new(address, path + "cbc:EndpointID"),
        .. Address(path + "cac:PostalAddress/", street, addition, secondAddition, city, postalCode, region, country),
        new(contact, path + "cac:Contact/cbc:Name"),
        new(phone, path + "cac:Contact/cbc:Telephone"),
        new(email, path + "cac:Contact/cbc:ElectronicMail"),
    ];

    private static TermPath[] Address(
        string path, string street, string addition, string secondAddition, string city, string postalCode,
        string region, string country) =>
    [
        new(street, path + "cbc:StreetName"),
        new(addition, path + "cbc:AdditionalStreetName"),
        new(secondAddition, path + "cac:AddressLine/cbc:Line"),
        new(city, path + "cbc:CityName"),
        new(postalCode, path + "cbc:PostalZone"),
        new(region, path + "cbc:CountrySubentity"),
        new(country, path + "cac:Country/cbc:IdentificationCode"),
    ];
}
