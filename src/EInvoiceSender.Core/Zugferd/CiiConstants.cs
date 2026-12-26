namespace EInvoiceSender.Core.Zugferd;

/// <summary>
/// Feste Zeichenketten des Formats UN/CEFACT Cross Industry Invoice.
///
/// Diese Werte sind in docs/E-INVOICE-STANDARD.md belegt und dort mit Quelle und
/// Vertrauensangabe dokumentiert. Sie dürfen nirgends im Code dupliziert
/// werden – bei einer Formatumstellung ist diese Datei die einzige Stelle,
/// die sich ändert.
/// </summary>
public static class CiiConstants
{
    /// <summary>Namensraum des Wurzelelements.</summary>
    public const string NsRsm = "urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100";

    /// <summary>Namensraum der wiederverwendbaren Geschäftsobjekte.</summary>
    public const string NsRam = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100";

    /// <summary>Namensraum der unqualifizierten Datentypen.</summary>
    public const string NsUdt = "urn:un:unece:uncefact:data:standard:UnqualifiedDataType:100";

    /// <summary>Namensraum der qualifizierten Datentypen.</summary>
    public const string NsQdt = "urn:un:unece:uncefact:data:standard:QualifiedDataType:100";

    /// <summary>Präfix für <see cref="NsRsm"/>.</summary>
    public const string PrefixRsm = "rsm";

    /// <summary>Präfix für <see cref="NsRam"/>.</summary>
    public const string PrefixRam = "ram";

    /// <summary>Präfix für <see cref="NsUdt"/>.</summary>
    public const string PrefixUdt = "udt";

    /// <summary>Präfix für <see cref="NsQdt"/>.</summary>
    public const string PrefixQdt = "qdt";

    /// <summary>Name des Wurzelelements.</summary>
    public const string RootElement = "CrossIndustryInvoice";

    /// <summary>
    /// Profilkennung des Profils EN 16931 (COMFORT).
    /// Belegt aus zwei unabhängigen Referenzimplementierungen, siehe
    /// docs/E-INVOICE-STANDARD.md, Abschnitt 2.1.
    /// </summary>
    public const string ProfileEn16931 = "urn:cen.eu:en16931:2017";

    /// <summary>
    /// Fassung der XRechnung, die diese Anwendung erzeugt. Gültig mindestens bis
    /// 31.07.2027; eine neue Fassung ändert Version und Kennung nur hier.
    /// </summary>
    public const string XRechnungVersion = "3.0";

    /// <summary>Profilkennung der XRechnung (BT-24).</summary>
    public const string ProfileXRechnung =
        ProfileEn16931 + "#compliant#urn:xeinkauf.de:kosit:xrechnung_" + XRechnungVersion;

    /// <summary>
    /// Geschäftsprozess (BT-23). In der XRechnung Pflicht; dies ist der Wert für
    /// eine gewöhnliche Rechnung.
    /// </summary>
    public const string BusinessProcessBilling = "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0";

    /// <summary>Formatbezeichnung einer XRechnung für den Prüfbericht.</summary>
    public const string XRechnungDescription = "XRechnung " + XRechnungVersion + " (CII), reine XML-Datei";

    /// <summary>Datumsformat 102 nach UNTDID 2379: <c>JJJJMMTT</c>.</summary>
    public const string DateFormatCode = "102";

    /// <summary>Steuerart Umsatzsteuer nach UNTDID 5153.</summary>
    public const string TaxTypeVat = "VAT";

    /// <summary>Schemakennung für die Umsatzsteuer-Identifikationsnummer.</summary>
    public const string TaxSchemeVatId = "VA";

    /// <summary>Schemakennung für die Steuernummer des Finanzamts.</summary>
    public const string TaxSchemeTaxNumber = "FC";

    /// <summary>Schemakennung einer elektronischen Adresse vom Typ E-Mail (EAS-Liste).</summary>
    public const string ElectronicAddressSchemeEmail = "EM";

    /// <summary>Dateiname, unter dem die XML im PDF eingebettet wird.</summary>
    public const string EmbeddedFileName = "factur-x.xml";

    /// <summary>MIME-Typ des eingebetteten Anhangs.</summary>
    public const string EmbeddedMimeType = "text/xml";

    /// <summary>Beziehung des Anhangs zum Dokument nach PDF/A-3.</summary>
    public const string EmbeddedRelationship = "Alternative";

    /// <summary>Beschreibungstext des Anhangs im PDF.</summary>
    public const string EmbeddedDescription = "Factur-X/ZUGFeRD Rechnung";

    /// <summary>
    /// Menschenlesbare Formatbezeichnung für den Validierungsbericht.
    ///
    /// **Was sich mit dem Versionssprung ändert – und was nicht.** Geändert hat
    /// sich allein die Fassung, gegen die abgeglichen wurde: ZUGFeRD 2.5.2 /
    /// Factur-X 1.09.2 mit der Syntaxfassung CII D22B. Unverändert bleiben
    /// Profilkennung, Namensräume, Anhangname, MIME-Typ, Dateibeziehung und
    /// die XMP-Angaben – sie sind über ZUGFeRD 2.1 bis 2.5 hinweg dieselben.
    /// Insbesondere bleibt <c>fx:Version</c> „1.0“: Das ist die Fassung des
    /// XMP-Extension-Schemas, nicht die des Standards.
    /// </summary>
    public const string FormatDescription =
        "ZUGFeRD 2.5.2 / Factur-X 1.09.2, Profil EN 16931 (CII D22B), PDF/A-3b";

    /// <summary>
    /// Bekannte Profilkennungen zur Erkennung eingehender Dateien.
    /// Wird nur gelesen, nie geschrieben – erzeugt werden ausschließlich
    /// <see cref="ProfileEn16931"/> und <see cref="ProfileXRechnung"/>.
    /// </summary>
    public static IReadOnlyDictionary<string, string> KnownProfiles { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["urn:factur-x.eu:1p0:minimum"] = "MINIMUM",
            ["urn:zugferd.de:2p0:minimum"] = "MINIMUM",
            ["urn:factur-x.eu:1p0:basicwl"] = "BASIC WL",
            ["urn:zugferd.de:2p0:basicwl"] = "BASIC WL",
            ["urn:cen.eu:en16931:2017#compliant#urn:factur-x.eu:1p0:basic"] = "BASIC",
            ["urn:cen.eu:en16931:2017#compliant#urn:zugferd.de:2p0:basic"] = "BASIC",
            ["urn:cen.eu:en16931:2017"] = "EN 16931 (COMFORT)",
            ["urn:cen.eu:en16931:2017#conformant#urn:factur-x.eu:1p0:extended"] = "EXTENDED",
            ["urn:cen.eu:en16931:2017#conformant#urn:zugferd.de:2p0:extended"] = "EXTENDED",
            [ProfileXRechnung] = "XRECHNUNG " + XRechnungVersion,
            ["urn:cen.eu:en16931:2017#compliant#urn:xoev-de:kosit:standard:xrechnung_3.0"] = "XRECHNUNG 3.0",
            ["urn:cen.eu:en16931:2017#compliant#urn:xoev-de:kosit:standard:xrechnung_2.3"] = "XRECHNUNG 2.3",
            ["urn:cen.eu:en16931:2017#compliant#urn:xoev-de:kosit:standard:xrechnung_2.2"] = "XRECHNUNG 2.2",
        };

    /// <summary>
    /// Liefert die lesbare Profilbezeichnung zu einer Kennung, oder die Kennung
    /// selbst, wenn sie unbekannt ist.
    /// </summary>
    public static string DescribeProfile(string? profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            return "unbekannt";
        }

        return KnownProfiles.TryGetValue(profileId, out string? name) ? name : profileId;
    }

    /// <summary>Sieht dieses Profil keine Positionen vor?</summary>
    public static bool HasNoLines(string? profileId) => DescribeProfile(profileId) is "MINIMUM" or "BASIC WL";
}
