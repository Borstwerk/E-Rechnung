namespace EInvoiceSender.Core.Models;

/// <summary>Eine Zeile des Entwurfs mit eigener Steuerkategorie.</summary>
internal interface IVatCategorized
{
    VatCategory VatCategory { get; set; }
}

/// <summary>
/// Die erkannten Zeilen mit 0 %, deren Grund die Rechnung nicht nennt
/// (ER-071-DET-01).
///
/// Wählt der Anwender bei einer davon die Steuerkategorie, gilt sie für alle,
/// die noch offen sind. Danach ist keine mehr offen. Selbst angelegte Zeilen
/// gehören nie dazu.
/// </summary>
internal sealed class OpenVatCategories
{
    private readonly HashSet<IVatCategorized> _rows = new(ReferenceEqualityComparer.Instance);

    public int Count => _rows.Count;

    public void Add(IVatCategorized row) => _rows.Add(row);

    /// <summary>Der Anwender hat die Steuer dieser Zeile selbst geregelt.</summary>
    public void Leave(IVatCategorized row) => _rows.Remove(row);

    public void Choose(IVatCategorized row, VatCategory category)
    {
        if (!_rows.Remove(row))
        {
            return;
        }

        IVatCategorized[] others = [.. _rows];
        _rows.Clear();

        foreach (IVatCategorized other in others)
        {
            other.VatCategory = category;
        }
    }
}
