using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Erkannte Angaben zu einer Partei.</summary>
public sealed record DetectedParty
{
    public DetectedValue<string>? Name { get; init; }
    public DetectedValue<string>? Street { get; init; }
    public DetectedValue<string>? PostalCode { get; init; }
    public DetectedValue<string>? City { get; init; }
    public DetectedValue<string>? Country { get; init; }
    public DetectedValue<string>? VatId { get; init; }
    public DetectedValue<string>? TaxNumber { get; init; }
    public DetectedValue<string>? Email { get; init; }

    /// <summary>Wurde überhaupt etwas erkannt?</summary>
    public bool HasAnything =>
        Name is not null || Street is not null || PostalCode is not null || City is not null
        || Country is not null || VatId is not null || TaxNumber is not null || Email is not null;
}

/// <summary>
/// Die eng begrenzten Unternehmensfelder, die eine Seller-Erkennung für die
/// ausdrückliche Übernahme in die eigene Firmenvorlage anbieten darf.
/// </summary>
public enum DetectedOwnCompanyFieldKind
{
    SellerName,
    SellerStreet,
    SellerPostalCode,
    SellerCity,
    SellerCountry,
    SellerEmail,
    SellerVatId,
    SellerTaxNumber,
    BankIban,
    BankBic,
}

/// <summary>
/// Ein konkreter, bestätigbarer Wert des erkannten eigenen Unternehmens.
/// Wert, Confidence und Evidenz bleiben gemeinsam erhalten, damit weder ein
/// beliebiger anderer PDF-Wert noch ein inzwischen geänderter Wert unter dem
/// Proposal gespeichert werden kann.
/// </summary>
public sealed record DetectedOwnCompanyField(
    DetectedOwnCompanyFieldKind Kind,
    string Value,
    DetectionConfidence Confidence,
    IReadOnlyList<string> Evidence);

/// <summary>
/// Kontrollierte Brücke zwischen konservativer Seller-Erkennung und der
/// ausdrücklichen SET-01-Speicheraktion. Das Proposal ist nur für den
/// aktuellen Rechnungsentwurf gültig und bewirkt selbst keinerlei Speicherung.
/// </summary>
public sealed record DetectedOwnCompanyProposal
{
    public IReadOnlyList<DetectedOwnCompanyField> Fields { get; init; } = [];

    public DetectedOwnCompanyField? Field(DetectedOwnCompanyFieldKind kind)
        => Fields.SingleOrDefault(field => field.Kind == kind);
}

/// <summary>Erkannte Summen aus der PDF.</summary>
public sealed record DetectedTotals
{
    public DetectedValue<decimal>? Net { get; init; }
    public DetectedValue<decimal>? Tax { get; init; }
    public DetectedValue<decimal>? Gross { get; init; }
    public DetectedValue<decimal>? Payable { get; init; }

    /// <summary>Die im Dokument gefundenen Steuersätze.</summary>
    public IReadOnlyList<DetectedValue<decimal>> VatRates { get; init; } = [];
}

/// <summary>
/// Alles, was aus einer PDF gelesen werden konnte.
///
/// Dieses Ergebnis ist **kein** Rechnungsmodell und lässt sich auch nicht in
/// eines verwandeln. Es füllt ausschließlich das Eingabeformular vor. Der
/// Weg lautet immer:
///
/// <c>PDF → InvoiceDetectionResult → InvoiceDraft → Prüfung durch den
/// Menschen → Invoice</c>
///
/// Damit ist bereits durch die Bauart ausgeschlossen, dass ein gelesener Wert
/// ungeprüft in der E-Rechnung landet.
/// </summary>
public sealed record InvoiceDetectionResult
{
    /// <summary>Enthielt die PDF überhaupt auswertbaren Text?</summary>
    public bool HasUsableText { get; init; }

    /// <summary>Anzahl ausgewerteter Seiten.</summary>
    public int PageCount { get; init; }

    // --- Dokument ----------------------------------------------------------
    public DetectedValue<string>? InvoiceNumber { get; init; }
    public DetectedValue<string>? OrderReference { get; init; }

    /// <summary>Die Leitweg-ID des Käufers. Andere Referenzen werden nicht erkannt.</summary>
    public DetectedValue<string>? BuyerReference { get; init; }
    public DetectedValue<DateOnly>? IssueDate { get; init; }
    public DetectedValue<DateOnly>? DeliveryDate { get; init; }
    public DetectedValue<DateOnly>? BillingPeriodStart { get; init; }
    public DetectedValue<DateOnly>? BillingPeriodEnd { get; init; }
    public DetectedValue<DateOnly>? DueDate { get; init; }

    /// <summary>Ein Zahlungsziel in Tagen. Ein gedrucktes Datum hat Vorrang.</summary>
    public DetectedValue<DetectedPaymentTerm>? PaymentTerm { get; init; }
    public DetectedValue<string>? Currency { get; init; }

    /// <summary>
    /// Die Art der Rechnung, wenn sie keine gewöhnliche ist. Immer nur ein
    /// Vorschlag zur Prüfung.
    /// </summary>
    public DetectedValue<InvoiceKind>? Kind { get; init; }

    /// <summary>
    /// Nennt die Überschrift Storno, Korrektur oder Gutschrift, ohne dass die
    /// Beträge dazu passen? Dann muss der Anwender die Art selbst wählen.
    /// </summary>
    public bool IsKindUnclear { get; init; }

    public DetectedValue<string>? PrecedingInvoiceNumber { get; init; }
    public DetectedValue<DateOnly>? PrecedingInvoiceDate { get; init; }

    // --- Parteien ----------------------------------------------------------
    public DetectedParty Seller { get; init; } = new();
    public DetectedParty Buyer { get; init; } = new();

    /// <summary>
    /// Ausschließlich bei einem ohne Firmenvorlage eindeutig erkannten Seller.
    /// Die Benutzeraktion entscheidet später, ob diese Werte gespeichert werden.
    /// </summary>
    public DetectedOwnCompanyProposal? OwnCompanyProposal { get; init; }

    // --- Bankverbindung ----------------------------------------------------
    public DetectedValue<string>? Iban { get; init; }
    public DetectedValue<string>? Bic { get; init; }

    // --- Summen ------------------------------------------------------------
    public DetectedTotals Totals { get; init; } = new();

    // --- Positionen --------------------------------------------------------

    /// <summary>
    /// Die vollständig gegatete Positionstabelle, sofern Phase A eine
    /// gefunden hat. Leer heißt: keine sichere Tabelle – nie „ein paar
    /// Zeilen davon“.
    ///
    /// **Bewusst intern.** Alle Verbraucher – <c>InvoiceDataDetector</c>,
    /// <c>DetectionOverview</c>, <c>DraftPrefiller</c> – liegen im Kern. Eine
    /// öffentliche Erkennungs-API entsteht dafür nicht, und damit bleiben auch
    /// <c>ExplicitLineTotal</c> und <c>Evidence</c> das, was sie sind: reine
    /// Erkennungs- und Gate-Evidenz, die nach außen niemanden angeht.
    /// </summary>
    internal IReadOnlyList<DetectedInvoiceLine> Lines { get; init; } = [];

    /// <summary>Warum <see cref="Lines"/> leer ist.</summary>
    internal PositionRejection PositionRejection { get; init; }

    /// <summary>
    /// Gefüllt, wenn die eingebaute Erkennung keinen Tabellenkopf gefunden
    /// hat. Dann, und nur dann, kann der Anwender die Spalten zuordnen.
    /// </summary>
    internal PositionSource? AssignableTable { get; init; }

    /// <summary>Lassen sich die Spalten der Tabelle von Hand zuordnen?</summary>
    public bool CanAssignColumns => AssignableTable is not null;

    /// <summary>Wurde die Tabelle mit einem gemerkten Aufbau gelesen?</summary>
    public bool UsesRememberedLayout { get; init; }

    /// <summary>
    /// Rabatt und Zuschläge auf die ganze Rechnung. Nur zusammen mit
    /// <see cref="Lines"/> gefüllt, denn erst die Positionen bestätigen sie.
    /// </summary>
    internal IReadOnlyList<DetectedAllowanceCharge> AllowancesAndCharges { get; init; } = [];

    /// <summary>
    /// Anzahlungen, deren Summe genau vom Gesamtbetrag zum Zahlbetrag führt.
    /// </summary>
    internal IReadOnlyList<DetectedPrepayment> Prepayments { get; init; } = [];

    /// <summary>Ein Ergebnis für eine Datei ohne auswertbaren Text.</summary>
    public static InvoiceDetectionResult WithoutText { get; } = new() { HasUsableText = false };

    /// <summary>
    /// Wurde überhaupt etwas Brauchbares gefunden?
    ///
    /// Positionen zählen mit: Das Phase-A-Gate kann über eine sichere
    /// Nettosumme allein halten. Ohne diesen Term wäre eine erkannte Tabelle
    /// vorhanden, während das Ergebnis meldet, es sei nichts gefunden worden.
    /// </summary>
    public bool HasAnything =>
        InvoiceNumber is not null || IssueDate is not null || Totals.Gross is not null
        || Seller.HasAnything || Buyer.HasAnything || Lines.Count > 0;
}
