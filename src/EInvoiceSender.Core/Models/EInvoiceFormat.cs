namespace EInvoiceSender.Core.Models;

/// <summary>
/// Was am Ende entsteht.
///
/// Der Anwender wählt das Format selbst. Die Anwendung weiß nicht, was der
/// Empfänger verlangt, und leitet es deshalb aus keiner Angabe ab.
/// </summary>
public enum EInvoiceFormat
{
    /// <summary>ZUGFeRD: eine PDF mit eingebetteten Rechnungsdaten. Regelfall.</summary>
    Zugferd,

    /// <summary>XRechnung: eine reine XML-Datei, wie Behörden sie verlangen.</summary>
    XRechnung,
}
