using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Liest die Zeilen zwischen Tabellenkopf und Summen, auch über mehrere
/// Seiten.
///
/// Zwischen Kopf und Summengrenze wird keine inhaltliche Zeile übersprungen.
/// Eine einzige nicht verstandene Zeile verwirft die ganze Tabelle.
/// </summary>
internal sealed class PositionTableBody
{
    private static readonly string[] EndMarkers =
    [
        "gesamt netto",
        "summe netto",
        "nettosumme",
        "nettobetrag",
        "zwischensumme",
        "umsatzsteuer",
        "mehrwertsteuer",
        "gesamt brutto",
        "gesamtbetrag",
        "rechnungsbetrag",
        "gesamtsumme",
        "zahlbetrag",
        "zu zahlen",
        "bruttobetrag",
        "endsumme",
    ];

    private readonly IReadOnlyList<PdfTextLine> _document;
    private readonly PdfTextLine[] _headerLines;
    private readonly HeaderLayout _header;
    private readonly decimal? _documentVatRate;
    private readonly DocumentAllowanceSection? _section;
    private readonly bool _smallBusiness;

    /// <summary>Die Zeilen unter den Köpfen; wiederholte Köpfe markieren den Seitenwechsel.</summary>
    private readonly PdfTextLine[] _rows;

    private readonly List<DetectedInvoiceLine> _positions = [];
    private readonly HashSet<int> _numbers = [];
    private readonly PositionGroup _group = new();

    private PdfTextLine _currentHeader;
    private double _lastConsumedTop;
    private bool _startsPage;
    private int _endIndex = -1;
    private PositionRejection _rejection;

    /// <param name="document">Alle Textzeilen des Dokuments.</param>
    /// <param name="headers">Der Kopf der Tabelle und seine Wiederholungen auf den Folgeseiten.</param>
    /// <param name="documentVatRate">
    /// Der Steuersatz, wenn die Tabelle keine eigene Spalte dafür hat.
    /// </param>
    /// <param name="section">
    /// Rabatt und Zuschläge auf die ganze Rechnung, falls sie mitgerechnet werden.
    /// </param>
    /// <param name="smallBusiness">Beruft sich das Dokument auf § 19 UStG?</param>
    public PositionTableBody(
        IReadOnlyList<PdfTextLine> document,
        HeaderLayout[] headers,
        decimal? documentVatRate,
        DocumentAllowanceSection? section,
        bool smallBusiness)
    {
        _document = document;
        _header = headers[0];
        _headerLines = [.. headers.Select(header => header.Line)];
        _documentVatRate = documentVatRate;
        _section = section;
        _smallBusiness = smallBusiness;
        _rows = PositionTablePages.Body(document, _headerLines);
        _currentHeader = _header.Line;
        _lastConsumedTop = _header.Line.Top;
    }

    public IReadOnlyList<DetectedInvoiceLine> Positions => _positions;

    /// <summary>Die Summe aller gelesenen Positionen ohne Steuer.</summary>
    public decimal NetTotal => _positions.Sum(NetAmount);

    /// <summary>Die Zeile, mit der die Positionen enden. Gültig nach erfolgreichem <see cref="Read"/>.</summary>
    public PdfTextLine EndLine => _rows[_endIndex];

    /// <summary>Ist <see cref="EndLine"/> eine schon geprüfte Zwischensumme?</summary>
    public bool EndsWithSubtotal { get; private set; }

    /// <summary>Die Zeile, an der das Lesen gescheitert ist, falls es an einer einzelnen lag.</summary>
    public PdfTextLine? RejectedLine { get; private set; }

    /// <summary>
    /// Die Spalten „Nicht verwenden“, unter denen ein Betrag steht. Gezählt
    /// wird bis zur ersten Summenzeile, also auch dann, wenn die Tabelle
    /// nicht aufgeht.
    /// </summary>
    public IReadOnlyList<int> IgnoredAmounts =>
    [
        .. _rows.TakeWhile(row => !IsEndBoundary(row.Text, _header.IsSigned))
            .SelectMany(row => PositionRowReader.IgnoredAmounts(row, _header))
            .Distinct().Order(),
    ];

    /// <summary>
    /// Liest die Tabelle einmal von oben nach unten. Liefert
    /// <see cref="PositionRejection.None"/>, wenn jede Zeile verstanden ist.
    /// </summary>
    public PositionRejection Read()
    {
        for (int index = 0; index < _rows.Length && _endIndex < 0; index++)
        {
            // Die Reihenfolge zählt: Was weiter oben steht, hat Vorrang.
            bool understood = TryStartPage(index)
                || IsCurrencyRowBelowHeader(index)
                || TryReadSumLine(index)
                || TryReadPosition(index)
                || TryReadCarry(index)
                || TryReadHeading(index)
                || TryContinueDescription(index)
                || TrySkipPageNotes(ref index);

            if (_rejection != PositionRejection.None)
            {
                RejectedLine = _rows[index];

                return _rejection;
            }

            // Was weder Position noch Fortsetzung ist, macht die scheinbar
            // vollständige Tabelle unzuverlässig.
            if (!understood)
            {
                RejectedLine = _rows[index];

                return PositionRejection.LineNotUnderstood;
            }
        }

        return CheckEnd();
    }

    private bool TryStartPage(int index)
    {
        PdfTextLine line = _rows[index];

        if (!_headerLines.Contains(line))
        {
            return false;
        }

        // Ein Übertrag kann auch über dem wiederholten Kopf stehen.
        if (LinesAbove(line).Any(above => PositionGroup.IsCarry(above.Text)
                                          && !_group.IsRunningTotal(above.Text)))
        {
            return Reject(PositionRejection.CarryMismatch);
        }

        _currentHeader = line;
        _lastConsumedTop = line.Top;
        _startsPage = true;

        return true;
    }

    /// <summary>
    /// Nur unmittelbar unter dem Kopf und nur einmal: Die Währungszeile
    /// gehört zur Beschriftung, nicht zum Tabellenkörper.
    /// </summary>
    private bool IsCurrencyRowBelowHeader(int index)
        => (index == 0 || _rows[index - 1] == _currentHeader)
           && PositionRowReader.IsCurrencyRow(_rows[index], _header, _currentHeader.Top);

    /// <summary>
    /// Liest eine Zwischensumme oder das Ende der Tabelle. „Zwischensumme“
    /// beendet eine Gruppe oder die ganze Tabelle. Den Unterschied macht, ob
    /// die Tabelle danach noch weitergeht.
    /// </summary>
    private bool TryReadSumLine(int index)
    {
        PdfTextLine line = _rows[index];

        bool isBoundary = IsEndBoundary(line.Text, _header.IsSigned)
            || (_section?.StartsWith(line, NetTotal) == true && !TableContinuesAfter(index));
        bool isSubtotal = _group.TryClose(line.Text) || _group.IsRunningTotal(line.Text);

        if (isSubtotal
            && (!isBoundary || TableContinuesAfter(index))
            && !PositionGroup.IsCarry(line.Text))
        {
            return true;
        }

        if (isBoundary)
        {
            _endIndex = index;
            EndsWithSubtotal = isSubtotal;
        }

        return isBoundary;
    }

    private bool TryReadPosition(int index)
    {
        PdfTextLine line = _rows[index];

        if (!PositionRowReader.TryReadPrimaryLine(
                line, _header, _documentVatRate, _positions.Count + 1, out DetectedInvoiceLine item))
        {
            return false;
        }

        // Auf der neuen Seite muss die Zählung weitergehen. Eine Lücke
        // hieße, dass am Seitenende eine Position fehlt.
        if (!_numbers.Add(item.Number)
            || (_startsPage && _positions.Count > 0 && item.Number != NextNumber()))
        {
            return Reject(PositionRejection.NumberingBroken);
        }

        _startsPage = false;
        _positions.Add(item);
        _group.Add(NetAmount(item));
        _lastConsumedTop = line.Top;

        return true;
    }

    private bool TryReadCarry(int index)
    {
        PdfTextLine line = _rows[index];

        if (!PositionGroup.IsCarry(line.Text))
        {
            return false;
        }

        if (!_group.IsRunningTotal(line.Text))
        {
            return Reject(PositionRejection.CarryMismatch);
        }

        // Geht die Tabelle nicht weiter, sind alle Positionen gelesen; nur
        // die Summen stehen auf der nächsten Seite.
        if (!TableContinuesAfter(index))
        {
            _endIndex = index;
        }

        return true;
    }

    /// <summary>Die Überschrift einer Gruppe, neu oder nach einem Seitenwechsel wiederholt.</summary>
    private bool TryReadHeading(int index)
        => (_startsPage && _group.RepeatsHeading(_rows[index].Text))
           || (HasPrimaryLine(_rows.Skip(index + 1).Take(1)) && _group.TryOpen(_rows[index].Text));

    private bool TryContinueDescription(int index)
    {
        PdfTextLine line = _rows[index];

        if (!_group.HasPositions
            || (_smallBusiness && SmallBusinessNoteDetector.IsNote(line.Text))
            || !PositionRowReader.TryReadDescriptionContinuation(
                line, _header, _lastConsumedTop, out string continuation))
        {
            return false;
        }

        DetectedInvoiceLine previous = _positions[^1];
        string description = string.IsNullOrWhiteSpace(previous.Description)
            ? continuation
            : previous.Description + " " + continuation;

        _positions[^1] = previous with
        {
            Description = description,
            Evidence = [.. previous.Evidence, line.Text],
        };
        _lastConsumedTop = line.Top;

        return true;
    }

    /// <summary>
    /// Unter dem Tabellenteil einer Seite dürfen Hinweise stehen, wenn die
    /// Tabelle weitergeht und keine der Zeilen einen Betrag nennt. Danach
    /// steht <paramref name="index"/> auf der letzten Zeile vor dem Kopf.
    /// </summary>
    private bool TrySkipPageNotes(ref int index)
    {
        int nextHeader = Array.FindIndex(_rows, index, _headerLines.Contains);

        if (_positions.Count == 0
            || nextHeader < 0
            || _rows[index..nextHeader].Any(PositionTablePages.HasAmount))
        {
            return false;
        }

        index = nextHeader - 1;

        return true;
    }

    private PositionRejection CheckEnd()
    {
        if (_positions.Count == 0 || _endIndex < 0 || _group.IsOpen)
        {
            return PositionRejection.EndNotFound;
        }

        // Eine Zwischensumme darf keine späteren Positionen verstecken. Auch
        // ein zweiter Tabellenkörper wird so verworfen, mit und ohne Kopf.
        //
        // Andere Seiten dürfen Begleittext enthalten, aber keinen zweiten
        // Tabellenkörper ohne eigenen Kopf. Geprüft wird ausschließlich mit
        // derselben Spaltengeometrie und derselben vollständigen Zeilenlogik;
        // ein beliebiger Text in der Beschreibungsspalte ist kein Verdacht.
        return TableContinuesAfter(_endIndex)
               || HasPrimaryLine(_document.Where(line => _headerLines.All(h => h.PageNumber != line.PageNumber)))
               || _headerLines.Skip(1).Any(repeated => HasPrimaryLine(LinesAbove(repeated)))
            ? PositionRejection.PositionsAfterEnd
            : PositionRejection.None;
    }

    /// <summary>Merkt den Grund. Die Zeile gilt damit als behandelt, und das Lesen endet.</summary>
    private bool Reject(PositionRejection reason)
    {
        _rejection = reason;

        return true;
    }

    private bool HasPrimaryLine(IEnumerable<PdfTextLine> candidates)
        => candidates.Any(line => PositionRowReader.TryReadPrimaryLine(
            line, _header, _documentVatRate, _positions.Count + 1, out _));

    private bool TableContinuesAfter(int index)
        => _rows.Skip(index + 1).Any(_headerLines.Contains)
           || HasPrimaryLine(_rows.Skip(index + 1));

    private IEnumerable<PdfTextLine> LinesAbove(PdfTextLine header)
        => _document.Where(line => line.PageNumber == header.PageNumber && line.Top < header.Top);

    /// <summary>Die nächste Nummer in derselben Schrittweite, etwa 3 nach 1, 2 oder 30 nach 10, 20.</summary>
    private int NextNumber()
        => (2 * _positions[^1].Number) - (_positions.Count > 1 ? _positions[^2].Number : 0);

    private static decimal NetAmount(DetectedInvoiceLine line)
        => Amounts.Round((line.Quantity * line.NetUnitPrice) - line.AllowanceAmount);

    private static bool IsEndBoundary(string text, bool signed)
    {
        string lower = text.ToLowerInvariant();

        return EndMarkers.Any(marker => lower.Contains(marker, StringComparison.Ordinal))
               || TotalsDetector.IsPlainSumLine(text, signed);
    }
}
