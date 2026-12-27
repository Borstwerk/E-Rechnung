using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Woher Steuersatz und Steuerkategorie der Positionen kommen.</summary>
/// <param name="DocumentRate">Der Satz des Dokuments, wenn die Tabelle keine eigene Spalte dafür hat.</param>
/// <param name="Exemption">Die Steuerkategorie, deren Grund das Dokument ausdrücklich nennt.</param>
internal sealed record PositionVatBasis(decimal? DocumentRate, VatCategory? Exemption)
{
    /// <summary>§ 19 UStG gilt für die ganze Rechnung, auch bei leerer Steuerspalte.</summary>
    public bool IsSmallBusiness => Exemption == VatCategory.Exempt;

    /// <summary>
    /// Ohne genannten Grund bleibt es auch bei 0 % bei der Regelbesteuerung.
    /// Die Regelprüfung lehnt das ab, bis der Anwender eine Kategorie wählt.
    /// </summary>
    public VatCategory CategoryFor(decimal rate)
        => rate == 0m ? Exemption ?? VatCategory.StandardRate : VatCategory.StandardRate;
}
