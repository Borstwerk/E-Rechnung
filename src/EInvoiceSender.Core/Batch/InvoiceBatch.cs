using EInvoiceSender.Core.Text;

namespace EInvoiceSender.Core.Batch;

/// <summary>Der Stand einer PDF in der Liste.</summary>
public enum BatchPdfState
{
    /// <summary>Noch nicht erledigt.</summary>
    Open,

    /// <summary>Die E-Rechnung wurde erzeugt.</summary>
    Done,

    /// <summary>Vom Anwender übersprungen. Lässt sich wieder aufrufen.</summary>
    Skipped,

    /// <summary>Die Prüfung in Schritt 1 hat die Datei abgelehnt.</summary>
    Unsuitable,
}

/// <summary>Eine PDF in der Liste.</summary>
public sealed class BatchPdf(string path)
{
    /// <summary>Vollständiger Pfad.</summary>
    public string Path { get; } = path;

    /// <summary>Der Dateiname ohne Pfad.</summary>
    public string FileName => System.IO.Path.GetFileName(Path);

    /// <summary>Der aktuelle Stand.</summary>
    public BatchPdfState State { get; internal set; }

    /// <summary>Der Stand in Worten.</summary>
    public string StateText => State switch
    {
        BatchPdfState.Done => "fertig",
        BatchPdfState.Skipped => "übersprungen",
        BatchPdfState.Unsuitable => "nicht geeignet",
        _ => "offen",
    };
}

/// <summary>
/// Die Liste mehrerer PDF-Rechnungen, die nacheinander bearbeitet werden
/// (ER-060-BAT-01).
///
/// Sie weiß nur, welche PDF gerade an der Reihe ist und wie es um die übrigen
/// steht. Geprüft und bestätigt wird jede Rechnung einzeln im gewohnten
/// Ablauf; einen Weg, mehrere auf einmal zu erzeugen, gibt es bewusst nicht.
///
/// Auch eine einzelne PDF steht hier drin. Kommen später weitere dazu, ist
/// sie damit die erste der Liste.
/// </summary>
public sealed class InvoiceBatch
{
    private readonly List<BatchPdf> _items = [];

    /// <summary>Meldet jede Änderung an Liste, Stand oder aktueller PDF.</summary>
    public event EventHandler? Changed;

    /// <summary>Alle PDFs in der Reihenfolge der Auswahl.</summary>
    public IReadOnlyList<BatchPdf> Items => _items;

    /// <summary>Die PDF, die gerade bearbeitet wird.</summary>
    public BatchPdf? Current { get; private set; }

    /// <summary>Gibt es mehr als eine PDF? Nur dann ist die Liste zu sehen.</summary>
    public bool HasSeveral => _items.Count > 1;

    /// <summary>Wie viele PDFs sind noch offen, die aktuelle eingeschlossen?</summary>
    public int OpenCount => Count(BatchPdfState.Open);

    /// <summary>Lässt sich die aktuelle PDF überspringen?</summary>
    public bool CanSkip => HasSeveral && Current?.State == BatchPdfState.Open;

    /// <summary>
    /// Ist die aktuelle PDF erledigt und wartet noch eine offene? Solange sie
    /// selbst offen ist, führt nur „Überspringen“ weiter.
    /// </summary>
    public bool CanMoveOn => HasSeveral && Current?.State != BatchPdfState.Open && OpenCount > 0;

    /// <summary>Etwa „Rechnung 2 von 5“.</summary>
    public string PositionText => Current is { } current
        ? $"Rechnung {_items.IndexOf(current) + 1} von {_items.Count}"
        : Plural.Count(_items.Count, "Rechnung", "Rechnungen");

    /// <summary>Etwa „3 offen, 1 fertig, 1 übersprungen“.</summary>
    public string SummaryText => string.Join(
        ", ",
        _items
            .GroupBy(item => item.State)
            .OrderBy(group => group.Key)
            .Select(group => $"{group.Count()} {group.First().StateText}"));

    /// <summary>Beginnt eine neue Liste. Die erste PDF ist an der Reihe.</summary>
    public void Start(IEnumerable<string> paths)
    {
        _items.Clear();
        Append(paths);
        Current = _items.FirstOrDefault();
        OnChanged();
    }

    /// <summary>
    /// Hängt weitere PDFs an, ohne die aktuelle zu berühren.
    /// </summary>
    /// <returns>Wie viele neu dazugekommen sind.</returns>
    public int Add(IEnumerable<string> paths)
    {
        int added = Append(paths);
        OnChanged();

        return added;
    }

    /// <summary>Hält den Stand einer PDF fest.</summary>
    public void Mark(BatchPdf pdf, BatchPdfState state)
    {
        ArgumentNullException.ThrowIfNull(pdf);

        pdf.State = state;
        OnChanged();
    }

    /// <summary>
    /// Ruft eine PDF auf. Sie gilt damit wieder als offen, auch wenn sie
    /// vorher übersprungen oder abgelehnt wurde.
    /// </summary>
    public void Open(BatchPdf pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);

        if (!CanOpen(pdf))
        {
            throw new InvalidOperationException("Diese PDF lässt sich nicht aufrufen.");
        }

        pdf.State = BatchPdfState.Open;
        Current = pdf;
        OnChanged();
    }

    /// <summary>
    /// Lässt sich diese PDF aufrufen? Nicht die aktuelle, denn sie ist schon
    /// da, und keine fertige, denn sonst entstünde dieselbe Rechnung zweimal.
    /// </summary>
    public bool CanOpen(BatchPdf pdf)
        => _items.Contains(pdf) && pdf != Current && pdf.State != BatchPdfState.Done;

    /// <summary>
    /// Die nächste offene PDF nach der aktuellen. Am Ende der Liste geht es
    /// vorn weiter, damit keine offene liegen bleibt.
    /// </summary>
    public BatchPdf? FindNextOpen()
    {
        int start = Current is null ? 0 : _items.IndexOf(Current) + 1;

        return _items.Skip(start).Concat(_items.Take(start))
            .FirstOrDefault(item => item != Current && item.State == BatchPdfState.Open);
    }

    /// <summary>Danach ist keine PDF mehr an der Reihe, die Liste bleibt stehen.</summary>
    public void LeaveCurrent()
    {
        Current = null;
        OnChanged();
    }

    /// <summary>Verwirft die Liste. Die Dateien selbst bleiben unberührt.</summary>
    public void Clear()
    {
        _items.Clear();
        Current = null;
        OnChanged();
    }

    private int Append(IEnumerable<string> paths)
    {
        int before = _items.Count;

        foreach (string path in paths)
        {
            string full = System.IO.Path.GetFullPath(path);

            // Windows unterscheidet Groß- und Kleinschreibung hier nicht.
            if (!_items.Exists(item => string.Equals(item.Path, full, StringComparison.OrdinalIgnoreCase)))
            {
                _items.Add(new BatchPdf(full));
            }
        }

        return _items.Count - before;
    }

    private int Count(BatchPdfState state) => _items.Count(item => item.State == state);

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
