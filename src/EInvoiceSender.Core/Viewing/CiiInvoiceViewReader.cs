using System.Xml;
using System.Xml.Linq;
using EInvoiceSender.Core.Zugferd;

namespace EInvoiceSender.Core.Viewing;

/// <summary>
/// Liest eine Rechnung in der XML-Sprache CII zum Ansehen. Die Zuordnung folgt
/// der Norm EN 16931-3-3; eine zweite Sprache braucht nur eigene Tabellen.
/// </summary>
internal static class CiiInvoiceViewReader
{
    private const string Transaction = "rsm:SupplyChainTradeTransaction/";
    private const string Agreement = Transaction + "ram:ApplicableHeaderTradeAgreement/";
    private const string Delivery = Transaction + "ram:ApplicableHeaderTradeDelivery/";
    private const string Settlement = Transaction + "ram:ApplicableHeaderTradeSettlement/";
    private const string Sums = Settlement + "ram:SpecifiedTradeSettlementHeaderMonetarySummation/";

    /// <summary>Die Art einer Kennung steht in CII daneben und nicht am Wert.</summary>
    private const string ReferenceType = "following-sibling::ram:ReferenceTypeCode";

    private static readonly TermPath[] DocumentPaths =
    [
        new("BT-24", "rsm:ExchangedDocumentContext/ram:GuidelineSpecifiedDocumentContextParameter/ram:ID"),
        new("BT-23", "rsm:ExchangedDocumentContext/ram:BusinessProcessSpecifiedDocumentContextParameter/ram:ID"),
        new("BT-1", "rsm:ExchangedDocument/ram:ID"),
        new("BT-2", "rsm:ExchangedDocument/ram:IssueDateTime/udt:DateTimeString"),
        new("BT-3", "rsm:ExchangedDocument/ram:TypeCode"),
        new("BT-5", Settlement + "ram:InvoiceCurrencyCode"),
        new("BT-6", Settlement + "ram:TaxCurrencyCode"),
        new("BT-7", Settlement + "ram:ApplicableTradeTax/ram:TaxPointDate/udt:DateString"),
        new("BT-8", Settlement + "ram:ApplicableTradeTax/ram:DueDateTypeCode"),
        new("BT-9", Settlement + "ram:SpecifiedTradePaymentTerms/ram:DueDateDateTime/udt:DateTimeString"),
        new("BT-10", Agreement + "ram:BuyerReference"),
        new("BT-11", Agreement + "ram:SpecifiedProcuringProject/ram:ID"),
        new("BT-11", Agreement + "ram:SpecifiedProcuringProject/ram:Name"),
        new("BT-12", Agreement + "ram:ContractReferencedDocument/ram:IssuerAssignedID"),
        new("BT-13", Agreement + "ram:BuyerOrderReferencedDocument/ram:IssuerAssignedID"),
        new("BT-14", Agreement + "ram:SellerOrderReferencedDocument/ram:IssuerAssignedID"),
        new("BT-15", Delivery + "ram:ReceivingAdviceReferencedDocument/ram:IssuerAssignedID"),
        new("BT-16", Delivery + "ram:DespatchAdviceReferencedDocument/ram:IssuerAssignedID"),
        new("BT-17", Agreement + "ram:AdditionalReferencedDocument[ram:TypeCode='50']/ram:IssuerAssignedID"),
        new("BT-18", Agreement + "ram:AdditionalReferencedDocument[ram:TypeCode='130']/ram:IssuerAssignedID", ReferenceType),
        new("BT-19", Settlement + "ram:ReceivableSpecifiedTradeAccountingAccount/ram:ID"),
        new("BT-20", Settlement + "ram:SpecifiedTradePaymentTerms/ram:Description"),
        new("BT-72", Delivery + "ram:ActualDeliverySupplyChainEvent/ram:OccurrenceDateTime/udt:DateTimeString"),
        new("BT-73", Settlement + "ram:BillingSpecifiedPeriod/ram:StartDateTime/udt:DateTimeString"),
        new("BT-74", Settlement + "ram:BillingSpecifiedPeriod/ram:EndDateTime/udt:DateTimeString"),
        new("BT-83", Settlement + "ram:PaymentReference"),
        new("BT-89", Settlement + "ram:SpecifiedTradePaymentTerms/ram:DirectDebitMandateID"),
        new("BT-90", Settlement + "ram:CreditorReferenceID"),

        new("BT-106", Sums + "ram:LineTotalAmount"),
        new("BT-107", Sums + "ram:AllowanceTotalAmount"),
        new("BT-108", Sums + "ram:ChargeTotalAmount"),
        new("BT-109", Sums + "ram:TaxBasisTotalAmount"),
        new("BT-110", Sums + "ram:TaxTotalAmount[not(@currencyID) or @currencyID=../../ram:InvoiceCurrencyCode]"),
        new("BT-111", Sums + "ram:TaxTotalAmount[@currencyID!=../../ram:InvoiceCurrencyCode]"),
        new("BT-112", Sums + "ram:GrandTotalAmount"),
        new("BT-113", Sums + "ram:TotalPrepaidAmount"),
        new("BT-114", Sums + "ram:RoundingAmount"),
        new("BT-115", Sums + "ram:DuePayableAmount"),

        .. Party(
            Agreement + "ram:SellerTradeParty/", "BT-27", "BT-28", "BT-29", "BT-30", "BT-31", "BT-34",
            "BT-35", "BT-36", "BT-162", "BT-37", "BT-38", "BT-39", "BT-40"),
        new("BT-32", Agreement + "ram:SellerTradeParty/ram:SpecifiedTaxRegistration/ram:ID[@schemeID='FC']"),
        new("BT-33", Agreement + "ram:SellerTradeParty/ram:Description"),
        .. Contact(Agreement + "ram:SellerTradeParty/", "BT-41", "BT-42", "BT-43"),

        .. Party(
            Agreement + "ram:BuyerTradeParty/", "BT-44", "BT-45", "BT-46", "BT-47", "BT-48", "BT-49",
            "BT-50", "BT-51", "BT-163", "BT-52", "BT-53", "BT-54", "BT-55"),
        .. Contact(Agreement + "ram:BuyerTradeParty/", "BT-56", "BT-57", "BT-58"),

        new("BT-59", Settlement + "ram:PayeeTradeParty/ram:Name"),
        new("BT-60", Settlement + "ram:PayeeTradeParty/ram:ID"),
        new("BT-60", Settlement + "ram:PayeeTradeParty/ram:GlobalID"),
        new("BT-61", Settlement + "ram:PayeeTradeParty/ram:SpecifiedLegalOrganization/ram:ID"),

        new("BT-62", Agreement + "ram:SellerTaxRepresentativeTradeParty/ram:Name"),
        new("BT-63", Agreement + "ram:SellerTaxRepresentativeTradeParty/ram:SpecifiedTaxRegistration/ram:ID[@schemeID='VA']"),
        .. Address(
            Agreement + "ram:SellerTaxRepresentativeTradeParty/",
            "BT-64", "BT-65", "BT-164", "BT-66", "BT-67", "BT-68", "BT-69"),

        new("BT-70", Delivery + "ram:ShipToTradeParty/ram:Name"),
        new("BT-71", Delivery + "ram:ShipToTradeParty/ram:ID"),
        new("BT-71", Delivery + "ram:ShipToTradeParty/ram:GlobalID"),
        .. Address(
            Delivery + "ram:ShipToTradeParty/",
            "BT-75", "BT-76", "BT-165", "BT-77", "BT-78", "BT-79", "BT-80"),
    ];

    private static readonly TermPath[] NotePaths =
        [new("BT-21", "ram:SubjectCode"), new("BT-22", "ram:Content")];

    private static readonly TermPath[] PrecedingPaths =
        [new("BT-25", "ram:IssuerAssignedID"), new("BT-26", "ram:FormattedIssueDateTime/qdt:DateTimeString")];

    private static readonly TermPath[] PaymentPaths =
    [
        new("BT-81", "ram:TypeCode"),
        new("BT-82", "ram:Information"),
        new("BT-84", "ram:PayeePartyCreditorFinancialAccount/ram:IBANID"),
        new("BT-84", "ram:PayeePartyCreditorFinancialAccount/ram:ProprietaryID"),
        new("BT-85", "ram:PayeePartyCreditorFinancialAccount/ram:AccountName"),
        new("BT-86", "ram:PayeeSpecifiedCreditorFinancialInstitution/ram:BICID"),
        new("BT-87", "ram:ApplicableTradeSettlementFinancialCard/ram:ID"),
        new("BT-88", "ram:ApplicableTradeSettlementFinancialCard/ram:CardholderName"),
        new("BT-91", "ram:PayerPartyDebtorFinancialAccount/ram:IBANID"),
    ];

    /// <summary>
    /// Rabatt und Zuschlag haben in der Norm eigene Nummern je Stelle. Gelesen
    /// wird überall unter denen des Rabatts; was es ist, sagt <c>CHARGE</c>.
    /// </summary>
    private static readonly TermPath[] ChargePaths =
    [
        new("CHARGE", "ram:ChargeIndicator/udt:Indicator"),
        new("BT-92", "ram:ActualAmount"),
        new("BT-93", "ram:BasisAmount"),
        new("BT-94", "ram:CalculationPercent"),
        new("BT-95", "ram:CategoryTradeTax/ram:CategoryCode"),
        new("BT-96", "ram:CategoryTradeTax/ram:RateApplicablePercent"),
        new("BT-97", "ram:Reason"),
        new("BT-98", "ram:ReasonCode"),
    ];

    private static readonly TermPath[] TaxPaths =
    [
        new("BT-116", "ram:BasisAmount"),
        new("BT-117", "ram:CalculatedAmount"),
        new("BT-118", "ram:CategoryCode"),
        new("BT-119", "ram:RateApplicablePercent"),
        new("BT-120", "ram:ExemptionReason"),
        new("BT-121", "ram:ExemptionReasonCode"),
    ];

    private static readonly TermPath[] AttachmentPaths =
    [
        new("BT-122", "ram:IssuerAssignedID"),
        new("BT-123", "ram:Name"),
        new("BT-124", "ram:URIID"),
        new("BT-125", "ram:AttachmentBinaryObject"),
        new("BT-125-1", "ram:AttachmentBinaryObject/@mimeCode"),
        new("BT-125-2", "ram:AttachmentBinaryObject/@filename"),
    ];

    private const string Product = "ram:SpecifiedTradeProduct/";
    private const string LineAgreement = "ram:SpecifiedLineTradeAgreement/";
    private const string LineSettlement = "ram:SpecifiedLineTradeSettlement/";

    private static readonly TermPath[] LinePaths =
    [
        new("BT-126", "ram:AssociatedDocumentLineDocument/ram:LineID"),
        new("BT-127", "ram:AssociatedDocumentLineDocument/ram:IncludedNote/ram:Content"),
        new("BT-128", LineSettlement + "ram:AdditionalReferencedDocument[ram:TypeCode='130']/ram:IssuerAssignedID", ReferenceType),
        new("BT-129", "ram:SpecifiedLineTradeDelivery/ram:BilledQuantity"),
        new("BT-130", "ram:SpecifiedLineTradeDelivery/ram:BilledQuantity/@unitCode"),
        new("BT-131", LineSettlement + "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:LineTotalAmount"),
        new("BT-132", LineAgreement + "ram:BuyerOrderReferencedDocument/ram:LineID"),
        new("BT-133", LineSettlement + "ram:ReceivableSpecifiedTradeAccountingAccount/ram:ID"),
        new("BT-134", LineSettlement + "ram:BillingSpecifiedPeriod/ram:StartDateTime/udt:DateTimeString"),
        new("BT-135", LineSettlement + "ram:BillingSpecifiedPeriod/ram:EndDateTime/udt:DateTimeString"),
        new("BT-146", LineAgreement + "ram:NetPriceProductTradePrice/ram:ChargeAmount"),
        new("BT-147", LineAgreement + "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:ActualAmount"),
        new("BT-148", LineAgreement + "ram:GrossPriceProductTradePrice/ram:ChargeAmount"),
        new("BT-149", LineAgreement + "ram:NetPriceProductTradePrice/ram:BasisQuantity"),
        new("BT-150", LineAgreement + "ram:NetPriceProductTradePrice/ram:BasisQuantity/@unitCode"),
        new("BT-149-G", LineAgreement + "ram:GrossPriceProductTradePrice/ram:BasisQuantity"),
        new("BT-150-G", LineAgreement + "ram:GrossPriceProductTradePrice/ram:BasisQuantity/@unitCode"),
        new("BT-151", LineSettlement + "ram:ApplicableTradeTax/ram:CategoryCode"),
        new("BT-152", LineSettlement + "ram:ApplicableTradeTax/ram:RateApplicablePercent"),
        new("BT-153", Product + "ram:Name"),
        new("BT-154", Product + "ram:Description"),
        new("BT-155", Product + "ram:SellerAssignedID"),
        new("BT-156", Product + "ram:BuyerAssignedID"),
        new("BT-157", Product + "ram:GlobalID"),
        new("BT-158", Product + "ram:DesignatedProductClassification/ram:ClassCode"),
        new("BT-158-2", Product + "ram:DesignatedProductClassification/ram:ClassCode/@listVersionID"),
        new("BT-159", Product + "ram:OriginTradeCountry/ram:ID"),
    ];

    public static ViewedInvoice Read(XElement root)
    {
        var namespaces = new XmlNamespaceManager(new NameTable());
        namespaces.AddNamespace(CiiConstants.PrefixRsm, CiiConstants.NsRsm);
        namespaces.AddNamespace(CiiConstants.PrefixRam, CiiConstants.NsRam);
        namespaces.AddNamespace(CiiConstants.PrefixUdt, CiiConstants.NsUdt);
        namespaces.AddNamespace(CiiConstants.PrefixQdt, CiiConstants.NsQdt);

        var reader = new XmlTermReader(root, namespaces);

        // Feste Werte der XML-Sprache. Die Kennzeichen „VA“ und „FC“ stecken
        // schon in der Zuordnung der Steuernummern.
        reader.Ignore("//ram:ApplicableTradeTax/ram:TypeCode | //ram:CategoryTradeTax/ram:TypeCode", "VAT");
        reader.Ignore("//ram:AppliedTradeAllowanceCharge/ram:ChargeIndicator/udt:Indicator", "false", "0");
        reader.Ignore(Agreement + "ram:SpecifiedProcuringProject/ram:Name", "Project reference");
        reader.Ignore(Agreement + "ram:AdditionalReferencedDocument/ram:TypeCode", "50", "130", "916");
        reader.Ignore(
            Transaction + "ram:IncludedSupplyChainTradeLineItem/" + LineSettlement
            + "ram:AdditionalReferencedDocument/ram:TypeCode",
            "130");

        return new ViewedInvoice
        {
            Document = reader.Group(root, DocumentPaths),
            Notes = reader.Groups(root, "rsm:ExchangedDocument/ram:IncludedNote", NotePaths),
            PrecedingInvoices = reader.Groups(root, Settlement + "ram:InvoiceReferencedDocument", PrecedingPaths),
            Payments = reader.Groups(root, Settlement + "ram:SpecifiedTradeSettlementPaymentMeans", PaymentPaths),
            Charges = reader.Groups(root, Settlement + "ram:SpecifiedTradeAllowanceCharge", ChargePaths),
            Taxes = reader.Groups(root, Settlement + "ram:ApplicableTradeTax", TaxPaths),
            Attachments = reader.Groups(
                root, Agreement + "ram:AdditionalReferencedDocument[ram:TypeCode='916']", AttachmentPaths),
            Lines =
            [
                .. reader.Elements(root, Transaction + "ram:IncludedSupplyChainTradeLineItem")
                    .Select(line => ReadLine(reader, line)),
            ],
            Unread = reader.Unread(),
        };
    }

    private static ViewedLine ReadLine(XmlTermReader reader, XElement line)
    {
        ViewedGroup details = reader.Group(line, LinePaths);

        // Eigenschaften (BG-32) sind Paare aus Name und Wert.
        IEnumerable<ViewedValue> attributes = reader
            .Elements(line, Product + "ram:ApplicableProductCharacteristic")
            .SelectMany(item => reader.Group(
                item, [new TermPath("BT-160", "ram:Description"), new TermPath("BT-161", "ram:Value")]).Values);

        return new ViewedLine(
            new ViewedGroup([.. details.Values, .. attributes]),
            reader.Groups(line, LineSettlement + "ram:SpecifiedTradeAllowanceCharge", ChargePaths));
    }

    private static TermPath[] Party(
        string path, string name, string tradingName, string id, string legalId, string vatId, string address,
        string street, string addition, string secondAddition, string city, string postalCode, string region,
        string country) =>
    [
        new(name, path + "ram:Name"),
        new(tradingName, path + "ram:SpecifiedLegalOrganization/ram:TradingBusinessName"),
        new(id, path + "ram:ID"),
        new(id, path + "ram:GlobalID"),
        new(legalId, path + "ram:SpecifiedLegalOrganization/ram:ID"),
        new(vatId, path + "ram:SpecifiedTaxRegistration/ram:ID[@schemeID='VA']"),
        new(address, path + "ram:URIUniversalCommunication/ram:URIID"),
        .. Address(path, street, addition, secondAddition, city, postalCode, region, country),
    ];

    private static TermPath[] Address(
        string path, string street, string addition, string secondAddition, string city, string postalCode,
        string region, string country) =>
    [
        new(street, path + "ram:PostalTradeAddress/ram:LineOne"),
        new(addition, path + "ram:PostalTradeAddress/ram:LineTwo"),
        new(secondAddition, path + "ram:PostalTradeAddress/ram:LineThree"),
        new(city, path + "ram:PostalTradeAddress/ram:CityName"),
        new(postalCode, path + "ram:PostalTradeAddress/ram:PostcodeCode"),
        new(region, path + "ram:PostalTradeAddress/ram:CountrySubDivisionName"),
        new(country, path + "ram:PostalTradeAddress/ram:CountryID"),
    ];

    private static TermPath[] Contact(string path, string name, string phone, string email) =>
    [
        new(name, path + "ram:DefinedTradeContact/ram:PersonName"),
        new(name, path + "ram:DefinedTradeContact/ram:DepartmentName"),
        new(phone, path + "ram:DefinedTradeContact/ram:TelephoneUniversalCommunication/ram:CompleteNumber"),
        new(email, path + "ram:DefinedTradeContact/ram:EmailURIUniversalCommunication/ram:URIID"),
    ];
}
