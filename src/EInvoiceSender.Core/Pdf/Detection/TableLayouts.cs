namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Die gemerkten Tabellenaufbauten als Ganzes: Obergrenze, Ersetzen und Anwenden.</summary>
public static class TableLayouts
{
    /// <summary>
    /// Mehr Aufbauten merkt sich die Anwendung nicht. Ist die Liste voll,
    /// löscht der Anwender selbst einen; von allein verschwindet keiner.
    /// </summary>
    public const int MaximumCount = 20;

    /// <summary>
    /// Was von einer gelesenen Datei brauchbar ist. Sie kann von Hand geändert
    /// sein; ein unvollständiger Eintrag zählt dann einfach nicht.
    /// </summary>
    public static IReadOnlyList<TableLayout> Usable(IEnumerable<TableLayout?>? layouts)
        => [.. (layouts ?? []).OfType<TableLayout>().Where(IsUsable).Take(MaximumCount)];

    /// <summary>Der gemerkte Eintrag mit denselben Überschriften, falls es einen gibt.</summary>
    public static TableLayout? Find(IReadOnlyList<TableLayout> layouts, TableLayout layout)
        => layouts.FirstOrDefault(layout.HasSameHeadings);

    /// <summary>Passt der Aufbau noch hinein? Ersetzen geht immer.</summary>
    public static bool HasRoomFor(IReadOnlyList<TableLayout> layouts, TableLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layouts);

        return layouts.Count < MaximumCount || Find(layouts, layout) is not null;
    }

    /// <summary>
    /// Die Liste mit dem neuen Aufbau. Ein Eintrag mit denselben Überschriften
    /// wird ersetzt, sonst passten später zwei und keiner würde verwendet.
    /// </summary>
    public static IReadOnlyList<TableLayout> Remember(IReadOnlyList<TableLayout> layouts, TableLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        if (!HasRoomFor(layouts, layout))
        {
            throw new InvalidOperationException("Es sind schon so viele Aufbauten gemerkt wie erlaubt.");
        }

        return [.. layouts.Where(existing => !existing.HasSameHeadings(layout)), layout];
    }

    /// <summary>
    /// Würde dieser Aufbau eine andere Zuordnung ersetzen? Dann fragt die
    /// Oberfläche vorher.
    /// </summary>
    public static bool ChangesExisting(IReadOnlyList<TableLayout> layouts, TableLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        return Find(layouts, layout) is { } existing && !existing.Headings.SequenceEqual(layout.Headings);
    }

    /// <summary>Die Liste ohne genau diesen Eintrag. Gleiche Überschriften allein genügen nicht.</summary>
    public static IReadOnlyList<TableLayout> Remove(IReadOnlyList<TableLayout> layouts, TableLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layouts);
        ArgumentNullException.ThrowIfNull(layout);

        List<TableLayout> remaining = [.. layouts];
        int index = remaining.FindIndex(existing
            => existing.SavedOn == layout.SavedOn && existing.Headings.SequenceEqual(layout.Headings));

        if (index >= 0)
        {
            remaining.RemoveAt(index);
        }

        return remaining;
    }

    /// <summary>
    /// Liest die Tabelle mit einem gemerkten Aufbau, wenn die eingebaute
    /// Erkennung keinen Kopf gefunden hat und genau einer passt.
    /// </summary>
    internal static InvoiceDetectionResult Apply(
        InvoiceDetectionResult detection, IReadOnlyList<TableLayout> layouts)
    {
        if (detection.AssignableTable is not { } source)
        {
            return detection;
        }

        TableLayout[] matching =
            [.. Usable(layouts).Where(layout => AssignedTable.Find(source.Lines, layout).Headers.Length > 0)];

        PositionDetectionResult? positions = matching switch
        {
            [] => null,
            [var only] => AssignedTable.Read(source, only),
            _ => PositionDetectionResult.Rejected(PositionRejection.SeveralLayouts),
        };

        return positions is null
            ? detection
            : source.Complete(detection, positions) with { UsesRememberedLayout = matching.Length == 1 };
    }

    private static bool IsUsable(TableLayout layout)
        => layout.Headings is { Count: > 0 } headings
           && headings.All(heading => !string.IsNullOrWhiteSpace(heading?.Text) && Enum.IsDefined(heading.Role))
           && TableLayout.ProblemOf([.. headings.Select(heading => heading.Role)]).Length == 0;
}
