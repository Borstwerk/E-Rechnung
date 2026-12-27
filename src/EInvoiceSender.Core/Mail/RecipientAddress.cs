using System.Diagnostics.CodeAnalysis;
using System.Text;
using MimeKit;

namespace EInvoiceSender.Core.Mail;

/// <summary>
/// Liest eine von Hand eingetragene Empfängeradresse (ER-072-MAIL-01).
///
/// Geprüft wird nur, ob daraus ein Entwurf und ein <c>mailto:</c>-Verweis
/// entstehen können. Ob es die Adresse gibt, prüft hier niemand.
/// </summary>
internal static class RecipientAddress
{
    /// <summary>Nimmt genau eine Adresse an, auch mit Namen davor.</summary>
    public static bool TryParse(string input, [NotNullWhen(true)] out MailboxAddress? mailbox)
    {
        if (MailboxAddress.TryParse(input.Trim(), out mailbox) && IsUsable(input, mailbox))
        {
            return true;
        }

        mailbox = null;

        return false;
    }

    /// <summary>
    /// Die Adresse in der Schreibweise für Mailprogramme: Umlaute im
    /// Rechnernamen sind übersetzt, etwa <c>xn--kln-sna.example</c>.
    /// </summary>
    public static string Encode(MailboxAddress mailbox) => mailbox.GetAddress(idnEncode: true);

    private static bool IsUsable(string input, MailboxAddress mailbox)
    {
        string encoded = Encode(mailbox);

        // MimeKit überliest Leerzeichen innerhalb der Adresse. Aus einem
        // Tippfehler würde so stillschweigend eine andere Adresse, deshalb muss
        // das Ergebnis wörtlich in der Eingabe stehen.
        if (!input.Contains(mailbox.Address, StringComparison.Ordinal)
            && !input.Contains(encoded, StringComparison.Ordinal))
        {
            return false;
        }

        int at = encoded.LastIndexOf('@');
        string domain = encoded[(at + 1)..];

        return at > 0
               && Ascii.IsValid(domain)
               && Uri.CheckHostName(domain) == UriHostNameType.Dns;
    }
}
