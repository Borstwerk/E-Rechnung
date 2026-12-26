using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Text;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Eine Textzeile der PDF, wie sie zur Auswahl steht.</summary>
/// <param name="CanBeHeading">
/// Zeilen mit einem Betrag sind keine Überschriften. Sie lassen sich nicht
/// wählen, damit nie ein Betrag gespeichert wird.
/// </param>
public sealed record TableTextRow(int Number, int PageNumber, string Text, bool CanBeHeading);

/// <summary>Eine Überschrift, während der Anwender sie zuordnet.</summary>
/// <param name="Words">Ihre Wörter mit der Lage in der PDF.</param>
/// <param name="Role">Was darunter steht, oder <see langword="null"/>, solange das offen ist.</param>
public sealed record AssignedHeading(IReadOnlyList<PdfTextToken> Words, ColumnRole? Role)
{
    public string Text => string.Join(' ', Words.Select(word => word.Text));

    public bool CanSplit => Words.Count > 1;
}

/// <summary>Die Überschriften der gewählten Zeilen.</summary>
/// <param name="Problem">Warum es keine gibt, sonst leer.</param>
public sealed record HeadingSelection(IReadOnlyList<AssignedHeading> Headings, string Problem);

/// <summary>Eine gelesene Position in der Vorschau, fertig formatiert.</summary>
public sealed record TablePosition(
    int Number, string Name, string Quantity, string Unit, string UnitPrice, string Allowance,
    string VatRate, string Total)
{
    /// <summary>So nennen Vorleseprogramme die Zeile der Vorschau.</summary>
    public override string ToString() => $"{Number}. {Name}";
}

/// <summary>Was „Prüfen“ ergeben hat.</summary>
/// <param name="IsAccepted">Gehen alle Zeilen und die Rechnungssumme auf?</param>
/// <param name="Message">Das Ergebnis in einem Satz.</param>
/// <param name="Hints">Worauf der Anwender selbst achten muss.</param>
/// <param name="Positions">Die Vorschau. Leer, wenn etwas nicht aufgeht.</param>
public sealed record TableReading(
    bool IsAccepted, string Message, IReadOnlyList<string> Hints, IReadOnlyList<TablePosition> Positions)
{
    /// <summary>Der Aufbau, mit dem gelesen wurde. Merken lässt er sich nur, wenn alles aufgeht.</summary>
    public TableLayout? Layout { get; init; }

    /// <summary>Das vollständige Ergebnis zum Übernehmen.</summary>
    public InvoiceDetectionResult? Detection { get; init; }
}

/// <summary>
/// Ordnet die Spalten einer unbekannten Tabelle von Hand zu (ER-060-TAB-01).
///
/// Hier steht alles, was das Fenster entscheidet: welche Zeilen wählbar sind,
/// was vorausgewählt ist, was noch fehlt und ob die Tabelle aufgeht. Eine
/// Zuordnung sagt nur, wo etwas steht. Ob die Zahlen stimmen, prüfen dieselben
/// Regeln wie bei jeder anderen Tabelle.
/// </summary>
public sealed class TableAssignment
{
    /// <summary>So viele Zeilen darf eine Überschrift höchstens haben.</summary>
    public const int MaximumHeadingRows = AssignedTable.MaximumRows;

    private const int KnownHeadingsForSuggestion = 2;

    private readonly InvoiceDetectionResult _detection;
    private readonly PositionSource _source;

    private TableAssignment(InvoiceDetectionResult detection, PositionSource source)
    {
        _detection = detection;
        _source = source;
        Rows =
        [
            .. source.Lines.Select((line, index) => new TableTextRow(
                index, line.PageNumber, line.Text,
                line.Tokens.Count > 0 && !PositionTablePages.HasAmount(line))),
        ];
    }

    /// <summary>Alle Textzeilen der PDF in Lesereihenfolge.</summary>
    public IReadOnlyList<TableTextRow> Rows { get; }

    /// <summary>
    /// Die Zuordnung zu diesem Ergebnis, oder <see langword="null"/>, wenn die
    /// eingebaute Erkennung den Tabellenkopf schon kennt.
    /// </summary>
    public static TableAssignment? For(InvoiceDetectionResult? detection)
        => detection?.AssignableTable is { } source ? new TableAssignment(detection, source) : null;

    /// <summary>
    /// Der Satz über dem Knopf „Spalten zuordnen“ in Schritt 2. Leer, wenn es
    /// nichts zuzuordnen gibt.
    /// </summary>
    public static string Describe(InvoiceDetectionResult detection)
    {
        ArgumentNullException.ThrowIfNull(detection);

        return detection switch
        {
            { CanAssignColumns: false } => string.Empty,
            { Lines.Count: > 0 } =>
                "Die Positionen wurden mit Ihrem gemerkten Aufbau gelesen. Stimmt etwas nicht, ordnen Sie "
                + "die Spalten neu zu.",
            { PositionRejection: PositionRejection.SeveralLayouts } =>
                "Mehrere gemerkte Aufbauten passen zu dieser Tabelle. Deshalb wurde keiner verwendet. "
                + "Ordnen Sie die Spalten zu, oder löschen Sie in den Einstellungen die überzähligen.",
            { UsesRememberedLayout: true } =>
                "Die Tabelle geht mit Ihrem gemerkten Aufbau nicht auf. Ordnen Sie die Spalten neu zu, oder "
                + "tragen Sie die Positionen von Hand ein.",
            _ =>
                "Die Tabelle wurde nicht erkannt. Ordnen Sie die Spalten zu, dann liest die Anwendung die "
                + "Positionen ein.",
        };
    }

    /// <summary>
    /// Die Zeile, die am ehesten die Überschriften enthält: die mit den
    /// meisten bekannten. Ohne eine solche ist nichts vorausgewählt.
    /// </summary>
    public TableTextRow? SuggestRow()
        => Rows.Where(row => row.CanBeHeading)
            .Select(row => (Row: row, Known: KnownHeadings(row)))
            .Where(item => item.Known >= KnownHeadingsForSuggestion)
            .OrderByDescending(item => item.Known)
            .Select(item => item.Row)
            .FirstOrDefault();

    /// <summary>Liest die Überschriften aus bis zu drei aufeinanderfolgenden Zeilen.</summary>
    public HeadingSelection SelectRows(int first, int count)
    {
        if (first < 0 || first + count > Rows.Count)
        {
            return Rejected("Darunter stehen nicht genug Zeilen. Wählen Sie weniger Zeilen aus.");
        }

        if (Rows.Skip(first).Take(count).Any(row => !row.CanBeHeading))
        {
            return Rejected("In der Auswahl steht ein Betrag. Wählen Sie nur die Zeilen mit den Überschriften.");
        }

        if (AssignedTable.JoinRows(_source.Lines, first, count) is not { } line)
        {
            return Rejected("Diese Zeilen lassen sich nicht eindeutig zu Überschriften zusammensetzen. "
                + "Wählen Sie weniger Zeilen aus.");
        }

        return new HeadingSelection(
            Preselect([], TwoLineHeader.Cells(line, PositionTableHeader.MaximumWordGapInPoints), []), string.Empty);

        static HeadingSelection Rejected(string problem) => new([], problem);
    }

    /// <summary>Trennt eine Überschrift am größten Abstand zwischen zwei Wörtern.</summary>
    public static IReadOnlyList<AssignedHeading> Split(IReadOnlyList<AssignedHeading> headings, int index)
    {
        ArgumentNullException.ThrowIfNull(headings);

        IReadOnlyList<PdfTextToken> words = headings[index].Words;

        if (words.Count < 2)
        {
            return headings;
        }

        int cut = Enumerable.Range(1, words.Count - 1).MaxBy(next => words[next].Left - words[next - 1].Right);

        return Preselect(headings.Take(index), [[.. words.Take(cut)], [.. words.Skip(cut)]], headings.Skip(index + 1));
    }

    /// <summary>Macht aus einer Überschrift und der rechts daneben eine einzige.</summary>
    public static IReadOnlyList<AssignedHeading> JoinWithNext(IReadOnlyList<AssignedHeading> headings, int index)
    {
        ArgumentNullException.ThrowIfNull(headings);

        return index + 1 >= headings.Count
            ? headings
            : Preselect(
                headings.Take(index),
                [[.. headings[index].Words, .. headings[index + 1].Words]],
                headings.Skip(index + 2));
    }

    /// <summary>
    /// Liest die Tabelle mit dieser Zuordnung. Übernommen wird dabei noch
    /// nichts.
    /// </summary>
    public TableReading Read(IReadOnlyList<AssignedHeading> headings)
    {
        ArgumentNullException.ThrowIfNull(headings);

        if (headings.FirstOrDefault(heading => heading.Role is null) is { } open)
        {
            return Refused($"Wählen Sie aus, was unter „{open.Text}“ steht. Brauchen Sie die Spalte nicht, "
                + "nehmen Sie „Nicht verwenden“.");
        }

        if (TableLayout.ProblemOf([.. headings.Select(heading => heading.Role!.Value)]) is { Length: > 0 } problem)
        {
            return Refused(problem);
        }

        var layout = new TableLayout
        {
            Headings = [.. headings.Select(heading => new TableHeading(heading.Text, heading.Role!.Value))],
        };
        PositionDetectionResult result = AssignedTable.Read(_source, layout);
        string[] ignored = [.. result.IgnoredAmounts.Select(index => IgnoredAmount(headings[index].Text))];

        if (!result.HasPositions)
        {
            return Refused(Describe(result), ignored);
        }

        decimal net = result.Lines.Sum(Net);

        return new TableReading(
            IsAccepted: true,
            $"{Plural.Count(result.Lines.Count, "Position", "Positionen")} gelesen, zusammen "
            + $"{Money(net)} netto. Das passt zu den Summen der Rechnung.",
            [
                "Vergleichen Sie Menge und Einzelpreis mit Ihrer PDF. Sind beide vertauscht, fällt das beim "
                + "Rechnen nicht auf.",
                .. ignored,
                .. result.AllowancesAndCharges.Select(item =>
                    $"{(item.IsCharge ? "Ein Zuschlag" : "Ein Rabatt")} auf die ganze Rechnung gehört dazu: "
                    + $"{Money(item.Amount)}."),
            ],
            [.. result.Lines.Select(Preview)])
        {
            Layout = layout,
            Detection = _source.Complete(_detection, result) with { UsesRememberedLayout = false },
        };
    }

    private static TableReading Refused(string message, params string[] hints) => new(false, message, hints, []);

    private int KnownHeadings(TableTextRow row)
        => TwoLineHeader.Cells(_source.Lines[row.Number], PositionTableHeader.MaximumWordGapInPoints)
            .Select(cell => PositionTableHeader.KnownRole(cell.Select(word => word.Text)))
            .Where(role => role is not null)
            .Distinct()
            .Count();

    /// <summary>
    /// Ordnet neue Überschriften zu, soweit sie bekannt sind. Eine schon
    /// vergebene Rolle bleibt dabei offen, statt doppelt vorzukommen.
    /// </summary>
    private static AssignedHeading[] Preselect(
        IEnumerable<AssignedHeading> before,
        IEnumerable<IReadOnlyList<PdfTextToken>> cells,
        IEnumerable<AssignedHeading> after)
    {
        List<AssignedHeading> result = [.. before];
        AssignedHeading[] rest = [.. after];

        foreach (IReadOnlyList<PdfTextToken> words in cells)
        {
            ColumnRole? known = PositionTableHeader.KnownRole(words.Select(word => word.Text));
            bool isTaken = result.Concat(rest).Any(heading => heading.Role == known);

            result.Add(new AssignedHeading(words, isTaken ? null : known));
        }

        return [.. result, .. rest];
    }

    private static string IgnoredAmount(string heading)
        => $"Unter „{heading}“ stehen Beträge, die nicht verwendet werden. Gehören sie zum Preis, zum Beispiel "
           + "als Zuschlag, fehlen sie in der E-Rechnung.";

    private static string Describe(PositionDetectionResult result) => result.Rejection switch
    {
        PositionRejection.NoHeader =>
            "Die Spalten lassen sich nicht voneinander abgrenzen. Trennen Sie nur Überschriften, die "
            + "nebeneinander stehen.",
        PositionRejection.SeveralTables =>
            "Diese Überschriften kommen mehrmals vor. Mehrere Tabellen fasst die Anwendung nicht zusammen.",
        PositionRejection.VatRateUnclear =>
            "Der Steuersatz ist nicht eindeutig. Hat die Tabelle eine Spalte dafür, ordnen Sie sie zu.",
        PositionRejection.CarryMismatch =>
            "Ein Übertrag passt nicht zu den Positionen davor.",
        PositionRejection.NumberingBroken =>
            "Die Positionsnummern wiederholen sich oder haben eine Lücke.",
        PositionRejection.LineNotUnderstood when result.RejectedLine is { } line =>
            $"Diese Zeile passt nicht zur Zuordnung: „{line}“",
        PositionRejection.EndNotFound =>
            "Unter der Tabelle wurden keine Positionen oder keine Rechnungssumme gefunden.",
        PositionRejection.PositionsAfterEnd =>
            "Unter den Summen stehen noch weitere Positionen.",
        PositionRejection.AllowanceMismatch =>
            "Ein Rabatt oder Zuschlag auf die ganze Rechnung geht nicht auf.",
        PositionRejection.TotalsMismatch =>
            "Die Positionen ergeben nicht die Summe der Rechnung, oder diese Summe wurde nicht sicher erkannt.",
        _ => "Die Tabelle geht mit dieser Zuordnung nicht auf.",
    };

    private static TablePosition Preview(DetectedInvoiceLine line) => new(
        line.Number,
        line.Description is { Length: > 0 } description ? $"{line.Name} – {description}" : line.Name,
        line.Quantity.ToString("0.####", InvoiceWording.German),
        UnitCodeList.TryGetName(line.UnitCode, out string? unit) ? unit : line.UnitCode ?? "fehlt",
        line.NetUnitPrice.ToString("#,##0.00##", InvoiceWording.German),
        line.AllowanceAmount == 0m ? string.Empty : Money(line.AllowanceAmount),
        line.VatRate.ToString("0.##", InvoiceWording.German) + " %",
        Money(Net(line)));

    private static decimal Net(DetectedInvoiceLine line)
        => Amounts.Round((line.Quantity * line.NetUnitPrice) - line.AllowanceAmount);

    private static string Money(decimal value) => value.ToString("N2", InvoiceWording.German);
}
