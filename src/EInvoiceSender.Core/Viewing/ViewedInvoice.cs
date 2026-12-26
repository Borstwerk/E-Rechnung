namespace EInvoiceSender.Core.Viewing;

/// <summary>
/// Eine Angabe aus einer fremden E-Rechnung, so wie sie in der Datei steht.
/// Ein gültiges Datum ist einheitlich als <c>JJJJ-MM-TT</c> abgelegt, weil jede
/// XML-Sprache es anders schreibt.
/// </summary>
/// <param name="Term">Die Nummer der Norm, etwa <c>BT-1</c> für die Rechnungsnummer.</param>
/// <param name="Text">Der gelesene Wert.</param>
/// <param name="Qualifier">Bei einem Betrag die Währung, bei einer Kennung deren Liste.</param>
public sealed record ViewedValue(string Term, string Text, string? Qualifier = null);

/// <summary>Zusammengehörige Angaben, etwa eine Position oder ein Steuersatz.</summary>
public sealed record ViewedGroup(IReadOnlyList<ViewedValue> Values)
{
    /// <summary>Die erste Angabe zu dieser Nummer, falls es eine gibt.</summary>
    public string? First(string term) => Values.FirstOrDefault(value => value.Term == term)?.Text;
}

/// <summary>Eine Position mit ihren eigenen Rabatten und Zuschlägen.</summary>
public sealed record ViewedLine(ViewedGroup Details, IReadOnlyList<ViewedGroup> Charges);

/// <summary>Eine Stelle der Datei, die das Fenster nicht zeigt.</summary>
/// <param name="Path">Wo sie steht.</param>
/// <param name="Text">Der Wert, bei mehreren der erste.</param>
/// <param name="Count">Wie oft diese Stelle vorkommt.</param>
public sealed record UnreadValue(string Path, string Text, int Count);

/// <summary>
/// Der Inhalt einer fremden E-Rechnung zum Ansehen (ER-070-LES-01).
///
/// Bewusst nicht <see cref="Models.Invoice"/>: Eine fremde Rechnung darf
/// Pflichtangaben verletzen, Angaben doppelt nennen oder unbekannte Codes
/// verwenden. Hier steht nur, was gelesen wurde. Geordnet ist es nach den
/// Nummern der Norm, damit CII und UBL dieselbe Anzeige ergeben.
/// </summary>
public sealed record ViewedInvoice
{
    /// <summary>Angaben zur ganzen Rechnung, auch zu den Beteiligten.</summary>
    public required ViewedGroup Document { get; init; }

    /// <summary>Bemerkungen (BG-1).</summary>
    public IReadOnlyList<ViewedGroup> Notes { get; init; } = [];

    /// <summary>Frühere Rechnungen (BG-3).</summary>
    public IReadOnlyList<ViewedGroup> PrecedingInvoices { get; init; } = [];

    /// <summary>Zahlungswege (BG-16).</summary>
    public IReadOnlyList<ViewedGroup> Payments { get; init; } = [];

    /// <summary>Rabatte und Zuschläge auf die ganze Rechnung (BG-20, BG-21).</summary>
    public IReadOnlyList<ViewedGroup> Charges { get; init; } = [];

    /// <summary>Steuer je Satz (BG-23).</summary>
    public IReadOnlyList<ViewedGroup> Taxes { get; init; } = [];

    /// <summary>Beigefügte Unterlagen (BG-24).</summary>
    public IReadOnlyList<ViewedGroup> Attachments { get; init; } = [];

    /// <summary>Positionen (BG-25).</summary>
    public IReadOnlyList<ViewedLine> Lines { get; init; } = [];

    /// <summary>Angaben in der Datei, die keiner der Nummern oben zugeordnet sind.</summary>
    public IReadOnlyList<UnreadValue> Unread { get; init; } = [];
}
