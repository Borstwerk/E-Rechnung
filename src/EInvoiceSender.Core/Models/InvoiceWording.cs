using System.Globalization;
using EInvoiceSender.Core.Calculation;

namespace EInvoiceSender.Core.Models;

/// <summary>
/// Sätze über einen Beleg, die an mehreren Stellen gleich lauten müssen: in
/// der E-Rechnung, in der Kontrollansicht, im Prüfbericht und im
/// E-Mail-Entwurf.
/// </summary>
public static class InvoiceWording
{
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>
    /// Die Freitexte der E-Rechnung (BT-22): die eigene Bemerkung und der
    /// Verweis auf die ursprüngliche Rechnung.
    /// </summary>
    public static IReadOnlyList<string> Notes(Invoice invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        string?[] notes = [invoice.Note, ReferenceText(invoice)];

        return [.. notes.OfType<string>().Where(note => !string.IsNullOrWhiteSpace(note))];
    }

    /// <summary>Der Verweis als Satz, oder <c>null</c> ohne ursprüngliche Rechnung.</summary>
    public static string? ReferenceText(Invoice invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        if (invoice.PrecedingInvoice is not { } reference)
        {
            return null;
        }

        string name = reference.IssueDate is { } date
            ? $"Rechnung {reference.Number} vom {date.ToString("dd.MM.yyyy", German)}"
            : $"Rechnung {reference.Number}";

        return invoice.Kind switch
        {
            InvoiceKind.Replacement => $"Ersetzt {name}",
            InvoiceKind.CreditNote => $"Gutschrift zu {name}",
            _ => $"Korrektur zu {name}",
        };
    }

    /// <summary>Betreff des E-Mail-Entwurfs.</summary>
    public static string MailSubject(Invoice invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        return $"{invoice.Kind.ToDocumentName()} {invoice.InvoiceNumber}";
    }

    /// <summary>Der Beleg mitten im Satz: „anbei erhalten Sie …“.</summary>
    public static string MailObject(Invoice invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        string name = invoice.Kind == InvoiceKind.Replacement
            ? "korrigierte Rechnung"
            : invoice.Kind.ToDocumentName();

        return $"die {name} {invoice.InvoiceNumber}";
    }

    /// <summary>Wer zahlt an wen? Der Satz, an dem eine vertauschte Richtung auffällt.</summary>
    public static string PaymentDirection(Invoice invoice, InvoiceTotals totals)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(totals);

        decimal claim = invoice.Kind == InvoiceKind.CreditNote
            ? -totals.DuePayableAmount
            : totals.DuePayableAmount;
        string amount = $"{Math.Abs(claim).ToString("N2", German)} {invoice.Currency.Value}";
        string direction = claim switch
        {
            > 0m => $"Der Kunde zahlt {amount}.",
            < 0m => $"Der Kunde bekommt {amount} zurück.",
            _ => "Es ist nichts mehr zu zahlen.",
        };

        return invoice.Kind == InvoiceKind.Replacement && invoice.PrecedingInvoice is { } reference
            ? $"Ersetzt Rechnung {reference.Number}. {direction}"
            : direction;
    }
}
