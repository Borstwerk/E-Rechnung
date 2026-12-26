namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Was in einer Spalte der Positionstabelle steht.
///
/// Die Namen stehen in der Datei mit den gemerkten Aufbauten
/// (<see cref="TableLayout"/>) und dürfen sich deshalb nicht ändern.
/// </summary>
public enum ColumnRole
{
    Position,
    ArticleNumber,
    Description,
    Quantity,
    Unit,

    /// <summary>
    /// Bekannt, aber fachlich unbeteiligt: Das Lieferdatum je Position
    /// wird gelesen, damit die Spalte zugeordnet werden kann, und danach
    /// verworfen. Es erzeugt kein Rechnungsfeld.
    /// </summary>
    DeliveryDate,

    UnitPrice,

    /// <summary>Der Rabatt der Position, in Prozent oder Euro.</summary>
    Allowance,

    /// <summary>
    /// Der Nettogesamtpreis der Position. Er wird gegen Menge mal
    /// Einzelpreis abzüglich Rabatt geprüft und nicht als eigener Wert weitergetragen.
    /// </summary>
    LineTotal,

    Vat,

    /// <summary>
    /// Der ausgeschriebene Steuerbetrag der Position – reine Evidenz.
    /// Stimmt er nicht, ist die Tabelle nicht verstanden.
    /// </summary>
    LineVatAmount,

    /// <summary>
    /// Der ausgeschriebene Bruttobetrag der Position – ebenfalls reine
    /// Evidenz.
    /// </summary>
    LineGrossTotal,

    /// <summary>
    /// Vom Anwender ausdrücklich als „Nicht verwenden“ gekennzeichnet. Nur
    /// diese Rolle darf mehrfach vorkommen.
    /// </summary>
    Ignored,
}
