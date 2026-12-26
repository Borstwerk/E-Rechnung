using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Util;

namespace EInvoiceSender.Core.Pdf;

/// <summary>Eine Textzeile aus der PDF, mit ihrer Herkunft.</summary>
/// <param name="Text">Der Zeileninhalt, Wörter durch je ein Leerzeichen getrennt.</param>
/// <param name="PageNumber">Die Seite, beginnend bei 1.</param>
/// <param name="Top">
/// Abstand vom oberen Seitenrand in PDF-Punkten. Wird gebraucht, um Briefkopf
/// und Fußbereich von der Dokumentmitte zu unterscheiden.
/// </param>
public sealed record PdfTextLine(
    string Text,
    int PageNumber,
    double Top,
    IReadOnlyList<PdfTextSegment> Segments)
{
    /// <summary>
    /// Die einzelnen Wörter mit ihrer waagerechten Lage. Die bestehenden
    /// Segmente bleiben die Grundlage der Dokument-, Partei- und
    /// Summenerkennung; die feinere Geometrie steht ausschließlich
    /// Detektoren zur Verfügung, die echte Tabellenspalten unterscheiden
    /// müssen.
    /// </summary>
    public IReadOnlyList<PdfTextToken> Tokens { get; init; } = [];

    /// <summary>Der linke Rand des ersten Abschnitts.</summary>
    public double Left => Segments.Count > 0 ? Segments[0].Left : 0;
}

/// <summary>Ein einzelnes PDF-Wort mit seiner waagerechten Ausdehnung.</summary>
/// <param name="Text">Der von PdfPig gelesene Wortinhalt.</param>
/// <param name="Left">Linker Rand in PDF-Punkten.</param>
/// <param name="Right">Rechter Rand in PDF-Punkten.</param>
public sealed record PdfTextToken(string Text, double Left, double Right);

/// <summary>
/// Ein waagerecht zusammenhängender Textblock innerhalb einer Zeile.
///
/// Zweispaltige Rechnungen setzen Empfängerblock und Rechnungsdaten auf
/// dieselbe Grundlinie. Als eine Textzeile gelesen ergibt das Unsinn –
/// „Nordlicht Handel GmbH Rechnungsnummer: RE-2026-0815“. Die Abschnitte
/// halten deshalb fest, was räumlich zusammengehört, ohne dass die Zeile
/// selbst zerrissen wird: Summenzeilen brauchen Beschriftung und Betrag
/// weiterhin gemeinsam.
/// </summary>
/// <param name="Text">Der Inhalt des Abschnitts.</param>
/// <param name="Left">Sein linker Rand in PDF-Punkten.</param>
public sealed record PdfTextSegment(string Text, double Left);

/// <summary>Das Ergebnis der Textextraktion.</summary>
/// <param name="Lines">Alle Zeilen in Lesereihenfolge.</param>
/// <param name="PageCount">Anzahl der Seiten.</param>
/// <param name="HasUsableText">
/// Enthält die Datei genug Text, um eine Auswertung zu rechtfertigen? Bei
/// eingescannten Rechnungen ist das nicht der Fall.
/// </param>
public sealed record PdfTextResult(
    IReadOnlyList<PdfTextLine> Lines,
    int PageCount,
    bool HasUsableText)
{
    /// <summary>Ein Ergebnis ohne verwertbaren Text.</summary>
    public static PdfTextResult Empty { get; } = new([], 0, false);

    /// <summary>Der gesamte Text, Zeilen durch Zeilenumbruch getrennt.</summary>
    public string FullText => string.Join("\n", Lines.Select(l => l.Text));
}

/// <summary>Liest den bereits maschinenlesbaren Text einer PDF-Datei.</summary>
public interface IPdfTextExtractor
{
    /// <summary>
    /// Liest den eingebetteten Text. Es findet **keine** Texterkennung an
    /// Bildern statt und es verlässt nichts das Gerät.
    /// </summary>
    Task<PdfTextResult> ExtractAsync(string pdfPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Liest den eingebetteten Text einer PDF über PdfPig.
///
/// **Ausschließlich örtlich.** Die Datei wird gelesen, der Text im
/// Arbeitsspeicher gehalten und nach der Auswertung verworfen. Er wird nicht
/// gespeichert, nicht protokolliert und nicht übertragen.
///
/// **Kein OCR.** Ausgewertet wird nur Text, der bereits in der Datei steht.
/// Eine eingescannte Rechnung liefert hier nichts – das ist kein Fehler,
/// sondern die richtige Antwort, und der Anwender wird darauf hingewiesen.
///
/// Warum eine eigene Bibliothek: PdfSharp, das die Anwendung ohnehin
/// verwendet, kann PDF-Dateien schreiben und verändern, hat aber **keine**
/// Textextraktion. Aus den rohen Zeichenanweisungen lesbaren Text zu machen
/// hieße, Zeichensatzkodierungen und ToUnicode-Tabellen selbst umzusetzen.
/// Ein Fehler darin erzeugt still verfälschten Text – und der landete dann in
/// Rechnungsfeldern. Deshalb PdfPig (Apache-2.0), siehe
/// docs/THIRD-PARTY-NOTICES.md.
/// </summary>
public sealed partial class PdfTextExtractor(ILogger<PdfTextExtractor> logger) : IPdfTextExtractor
{
    private readonly ILogger<PdfTextExtractor> _logger = logger;

    /// <summary>
    /// So weit dürfen die Grundlinien einer Zeile höchstens auseinanderliegen.
    /// Das fängt die üblichen kleinen Schwankungen ab, ohne benachbarte Zeilen
    /// zu verschmelzen.
    /// </summary>
    private const double LineToleranceInPoints = 2.5;

    /// <summary>
    /// Unterhalb dieser Zeichenzahl gilt eine Datei als nicht auswertbar. Eine
    /// eingescannte Rechnung liefert oft ein paar Zeichen aus Metadaten oder
    /// einem Wasserzeichen; das ist keine Grundlage für eine Erkennung.
    /// </summary>
    private const int MinimumUsableCharacters = 120;

    /// <summary>
    /// Ab diesem waagerechten Abstand zwischen zwei Wörtern beginnt ein neuer
    /// Abschnitt. Der Wert liegt bewusst hoch: Innerhalb eines Textblocks
    /// stehen Wörter selten so weit auseinander, zwischen zwei Spalten fast
    /// immer.
    /// </summary>
    private const double ColumnGapInPoints = 60;

    /// <summary>
    /// So weit darf derselbe Buchstabe höchstens versetzt sein, um als
    /// Doppeldruck zu gelten. Zwei echte Buchstaben wie in „ll“ stehen etwa
    /// doppelt so weit auseinander.
    /// </summary>
    private const double DoublePrintOffsetInFontSizes = 0.1;

    /// <inheritdoc />
    public async Task<PdfTextResult> ExtractAsync(
        string pdfPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pdfPath);

        try
        {
            return await Task.Run(() => Extract(pdfPath, cancellationToken), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Die Erkennung ist eine Komfortfunktion. Schlägt sie fehl, wird
            // die Rechnung eben von Hand erfasst - der Ablauf läuft weiter.
            // Protokolliert wird nur die Fehlerart, niemals Dateiinhalt.
            string reason = exception.GetType().Name;
            LogExtractionFailed(reason);

            return PdfTextResult.Empty;
        }
    }

    private static PdfTextResult Extract(string pdfPath, CancellationToken cancellationToken)
    {
        using PdfDocument document = PdfDocument.Open(pdfPath);

        var lines = new List<PdfTextLine>();
        int characters = 0;

        foreach (Page page in document.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (PdfTextLine line in BuildLines(page))
            {
                lines.Add(line);
                characters += line.Text.Length;
            }
        }

        return new PdfTextResult(lines, document.NumberOfPages, characters >= MinimumUsableCharacters);
    }

    /// <summary>
    /// Fasst die Wörter einer Seite zu Zeilen zusammen.
    ///
    /// PdfPig liefert einzelne Wörter mit ihrer Lage. Für die Erkennung ist
    /// die Zeile die entscheidende Einheit: "Rechnungsnummer: RE-2026-0815"
    /// ergibt nur zusammenhängend einen Sinn.
    /// </summary>
    private static IEnumerable<PdfTextLine> BuildLines(Page page)
    {
        Word[] words = ReadWords(page);

        if (words.Length == 0)
        {
            yield break;
        }

        double pageTop = page.Height;

        foreach (Word[] row in SplitIntoRows([.. words.OrderByDescending(Baseline)]))
        {
            Word[] orderedWords = [.. row.OrderBy(w => w.BoundingBox.Left)];
            List<PdfTextSegment> segments = SplitIntoSegments(orderedWords);

            if (segments.Count == 0)
            {
                continue;
            }

            string text = string.Join(" ", segments.Select(s => s.Text));

            yield return new PdfTextLine(text, page.Number, pageTop - Baseline(row[0]), segments)
            {
                Tokens =
                [
                    .. orderedWords.Select(word => new PdfTextToken(
                        word.Text, word.BoundingBox.Left, word.BoundingBox.Right)),
                ],
            };
        }
    }

    /// <summary>
    /// Die Wörter der Seite in der Richtung, in der ihr meister Text steht.
    ///
    /// Quer dazu stehender Text, etwa am Rand eines Briefpapiers, gehört zu
    /// keiner Zeile. Er bliebe sonst mitten in einer hängen, die zufällig auf
    /// seiner Höhe beginnt.
    /// </summary>
    private static Word[] ReadWords(Page page)
        => DefaultWordExtractor.Instance.GetWords(WithoutDoublePrint(page.Letters))
            .GroupBy(word => word.TextOrientation)
            .MaxBy(group => group.Sum(word => word.Letters.Count))?
            .ToArray() ?? [];

    /// <summary>
    /// Manche Druckertreiber drucken jeden Buchstaben leicht versetzt
    /// mehrfach, damit er fett aussieht. Jeder zählt nur einmal, sonst hieße
    /// es „RReecchhnnuunngg“.
    ///
    /// Der zulässige Versatz ist für alle Zeichen gleich. Hinge er von ihrer
    /// Breite ab, blieben schmale Ziffern doppelt stehen, und aus „5012“ würde
    /// eine glaubwürdige falsche Nummer „50112“.
    /// </summary>
    private static List<Letter> WithoutDoublePrint(IReadOnlyList<Letter> letters)
    {
        var printed = new List<Letter>(letters.Count);
        var places = new Dictionary<string, List<PdfPoint>>();

        foreach (Letter letter in letters)
        {
            if (!places.TryGetValue(letter.Value, out List<PdfPoint>? known))
            {
                places.Add(letter.Value, known = []);
            }

            double tolerance = letter.PointSize * DoublePrintOffsetInFontSizes;

            if (!known.Exists(place => Math.Abs(place.X - letter.StartBaseLine.X) <= tolerance
                                       && Math.Abs(place.Y - letter.StartBaseLine.Y) <= tolerance))
            {
                known.Add(letter.StartBaseLine);
                printed.Add(letter);
            }
        }

        return printed;
    }

    /// <summary>
    /// Trennt die von oben nach unten sortierten Wörter in Zeilen. Liegen sie
    /// weiter auseinander, als eine Zeile hoch sein darf, wird an der größten
    /// Lücke geteilt, bis jeder Teil passt.
    /// </summary>
    private static IEnumerable<Word[]> SplitIntoRows(Word[] words)
    {
        var pending = new Stack<Word[]>([words]);

        while (pending.TryPop(out Word[]? row))
        {
            if (Baseline(row[0]) - Baseline(row[^1]) <= LineToleranceInPoints)
            {
                yield return row;
                continue;
            }

            int split = Enumerable.Range(1, row.Length - 1)
                .MaxBy(index => Baseline(row[index - 1]) - Baseline(row[index]));

            pending.Push(row[split..]);
            pending.Push(row[..split]);
        }
    }

    /// <summary>
    /// Die Grundlinie des Wortes. Der untere Rand taugt dafür nicht: Er liegt
    /// bei Buchstaben wie „g“ oder „p“ tiefer als bei anderen.
    /// </summary>
    private static double Baseline(Word word) => word.Letters[0].StartBaseLine.Y;

    /// <summary>
    /// Zerlegt die Wörter einer Grundlinie dort in Abschnitte, wo eine große
    /// Lücke auf einen Spaltenwechsel hindeutet.
    /// </summary>
    private static List<PdfTextSegment> SplitIntoSegments(IReadOnlyList<Word> words)
    {
        var segments = new List<PdfTextSegment>();
        var builder = new StringBuilder();
        double left = 0;
        double previousRight = 0;

        foreach (Word word in words)
        {
            bool startsNewSegment = builder.Length > 0
                                    && word.BoundingBox.Left - previousRight > ColumnGapInPoints;

            if (startsNewSegment)
            {
                Flush(segments, builder, left);
            }

            if (builder.Length == 0)
            {
                left = word.BoundingBox.Left;
            }
            else
            {
                builder.Append(' ');
            }

            builder.Append(word.Text);
            previousRight = word.BoundingBox.Right;
        }

        Flush(segments, builder, left);

        return segments;
    }

    private static void Flush(List<PdfTextSegment> segments, StringBuilder builder, double left)
    {
        string text = builder.ToString().Trim();

        if (text.Length > 0)
        {
            segments.Add(new PdfTextSegment(text, left));
        }

        builder.Clear();
    }

    [LoggerMessage(
        EventId = 4200,
        Level = LogLevel.Information,
        Message = "Der PDF-Text konnte nicht ausgewertet werden ({Reason}). Die Rechnungsdaten "
                  + "werden von Hand erfasst.")]
    private partial void LogExtractionFailed(string reason);
}
