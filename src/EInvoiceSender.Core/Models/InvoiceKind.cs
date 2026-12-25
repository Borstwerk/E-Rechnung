namespace EInvoiceSender.Core.Models;

/// <summary>
/// Welche Art von Beleg entsteht. Der Code der Norm (BT-3) unterscheidet
/// Storno und ersetzende Rechnung nicht; für den Anwender und für die Prüfung
/// der Vorzeichen ist es aber der entscheidende Unterschied.
/// </summary>
public enum InvoiceKind
{
    /// <summary>Gewöhnliche Rechnung, auch Abschlags- und Schlussrechnung.</summary>
    Invoice,

    /// <summary>Storno oder Teilkorrektur: enthält nur den Unterschied zur alten Rechnung.</summary>
    Cancellation,

    /// <summary>Korrigierte Rechnung mit neuem vollem Betrag, tritt an die Stelle der alten.</summary>
    Replacement,

    /// <summary>Gutschrift an den Kunden. Positive Beträge bedeuten hier eine Erstattung.</summary>
    CreditNote,
}

/// <summary>Verweis auf die ursprüngliche Rechnung (BG-3).</summary>
/// <param name="Number">Rechnungsnummer (BT-25).</param>
/// <param name="IssueDate">Rechnungsdatum (BT-26), freiwillig.</param>
public sealed record InvoiceReference(string Number, DateOnly? IssueDate = null);

/// <summary>Zuordnungen zur Belegart.</summary>
public static class InvoiceKinds
{
    /// <summary>Der Rechnungsartcode (BT-3).</summary>
    public static InvoiceTypeCode ToTypeCode(this InvoiceKind kind) => kind switch
    {
        InvoiceKind.Cancellation or InvoiceKind.Replacement => InvoiceTypeCode.CorrectedInvoice,
        InvoiceKind.CreditNote => InvoiceTypeCode.CreditNote,
        _ => InvoiceTypeCode.CommercialInvoice,
    };

    /// <summary>So heißt die Art in der Auswahl.</summary>
    public static string ToDisplayText(this InvoiceKind kind) => kind switch
    {
        InvoiceKind.Cancellation => "Storno oder Teilkorrektur",
        InvoiceKind.Replacement => "Korrigierte Rechnung, ersetzt die alte",
        InvoiceKind.CreditNote => "Gutschrift an den Kunden",
        _ => "Rechnung",
    };

    /// <summary>So heißt der Beleg in Betreff, Dateiangaben und Bericht.</summary>
    public static string ToDocumentName(this InvoiceKind kind) => kind switch
    {
        InvoiceKind.Cancellation => "Rechnungskorrektur",
        InvoiceKind.Replacement => "Korrigierte Rechnung",
        InvoiceKind.CreditNote => "Gutschrift",
        _ => "Rechnung",
    };

    /// <summary>
    /// Geht es in der Regel um eine Erstattung? Dann gibt es kein
    /// Zahlungsziel des Kunden.
    /// </summary>
    public static bool IsUsuallyRefund(this InvoiceKind kind)
        => kind is InvoiceKind.Cancellation or InvoiceKind.CreditNote;
}
