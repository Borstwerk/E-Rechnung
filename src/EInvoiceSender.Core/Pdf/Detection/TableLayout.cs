using System.Text.Json.Serialization;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Eine Überschrift der Positionstabelle und was darunter steht.</summary>
/// <param name="Text">Der Wortlaut. Mehrere Wörter trennt ein Leerzeichen.</param>
/// <param name="Role">Die Zuordnung des Anwenders.</param>
public sealed record TableHeading(
    string Text,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ColumnRole>))] ColumnRole Role);

/// <summary>
/// Ein Tabellenaufbau, den der Anwender zugeordnet hat (ER-060-TAB-01).
///
/// **Mehr wird nicht gemerkt.** Die Lage der Spalten, Beträge, Namen und
/// Dateinamen gehören ausdrücklich nicht dazu. Die Lage kommt bei jeder
/// Rechnung aus der PDF selbst.
/// </summary>
public sealed record TableLayout
{
    private static readonly ColumnRole[] Mandatory =
        [ColumnRole.Description, ColumnRole.Quantity, ColumnRole.UnitPrice];

    /// <summary>Die Überschriften von links nach rechts.</summary>
    public IReadOnlyList<TableHeading> Headings { get; init; } = [];

    /// <summary>Der Tag, an dem dieser Aufbau gemerkt wurde.</summary>
    public DateOnly SavedOn { get; init; }

    /// <summary>Alle Überschriften in einer Zeile, zum Wiedererkennen.</summary>
    [JsonIgnore]
    public string HeadingText => string.Join(" | ", Headings.Select(heading => heading.Text));

    /// <summary>
    /// Die vergleichbaren Wörter aller Überschriften. Zwei Köpfe sind nur
    /// gleich, wenn diese Folge vollständig übereinstimmt.
    /// </summary>
    [JsonIgnore]
    internal IReadOnlyList<string> Words =>
        [.. Headings.SelectMany(heading => WordsOf(heading.Text)).Select(PositionTableHeader.NormalizeHeaderToken)];

    internal static string[] WordsOf(string text)
        => text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Haben beide denselben Kopf, gleich wie die Spalten zugeordnet sind?</summary>
    public bool HasSameHeadings(TableLayout other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Words.SequenceEqual(other.Words);
    }

    /// <summary>
    /// Was an der Zuordnung noch nicht stimmt, in einem Satz. Leer, wenn die
    /// Tabelle damit gelesen werden kann.
    /// </summary>
    internal static string ProblemOf(IReadOnlyList<ColumnRole> roles)
    {
        ColumnRole[] used = [.. roles.Where(role => role != ColumnRole.Ignored)];

        if (used.GroupBy(role => role).FirstOrDefault(group => group.Count() > 1) is { } repeated)
        {
            return $"„{ColumnRoleText.Of(repeated.Key)}“ ist mehrfach zugeordnet. Jede Angabe gibt es nur einmal.";
        }

        ColumnRole[] missing = [.. Mandatory.Except(used)];

        if (missing.Length > 0)
        {
            return $"Es fehlt noch: {string.Join(", ", missing.Select(ColumnRoleText.Of))}.";
        }

        return PositionTableHeader.HasSupportedOrder(used)
            ? string.Empty
            : "Spalten in dieser Reihenfolge kann die Anwendung nicht sicher lesen. Bezeichnung und Menge "
              + "müssen links vom Einzelpreis stehen, Summen und Steuer rechts davon und ein Rabatt "
              + "zwischen Einzelpreis und Gesamtpreis.";
    }
}

/// <summary>Die deutschen Namen der Spaltenrollen.</summary>
public static class ColumnRoleText
{
    /// <summary>Alle Rollen in der Reihenfolge, in der sie zur Auswahl stehen.</summary>
    public static IReadOnlyList<ColumnRole> Choices { get; } = Enum.GetValues<ColumnRole>();

    public static string Of(ColumnRole role) => role switch
    {
        ColumnRole.Position => "Positionsnummer",
        ColumnRole.ArticleNumber => "Artikelnummer",
        ColumnRole.Description => "Bezeichnung",
        ColumnRole.Quantity => "Menge",
        ColumnRole.Unit => "Einheit",
        ColumnRole.DeliveryDate => "Lieferdatum",
        ColumnRole.UnitPrice => "Einzelpreis",
        ColumnRole.Allowance => "Rabatt",
        ColumnRole.LineTotal => "Gesamtpreis (netto)",
        ColumnRole.Vat => "Steuersatz",
        ColumnRole.LineVatAmount => "Steuerbetrag",
        ColumnRole.LineGrossTotal => "Bruttobetrag",
        _ => "Nicht verwenden",
    };
}
