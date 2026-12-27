using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Text;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Formuliert, was die Vorbefüllung getan hat – der Satz über dem Formular in
/// Schritt 2.
///
/// Diese Klasse steht bewusst im Kern und nicht in der Oberfläche, aus
/// demselben Grund wie <see cref="DetectionOverview"/>: Sie entscheidet,
/// **was** gemeldet wird, und ist damit ohne WPF prüfbar. Wie der Satz
/// aussieht – Schriftgrad, Farbe, Platz – entscheidet die Oberfläche.
///
/// **Drei Aussagen, die nicht dasselbe sind:**
///
/// 1. Wie viele Einzelfelder wurden übernommen.
/// 2. Wie viele Rechnungspositionen wurden übernommen.
/// 3. Wie viele erkannte Positionen wurden **nicht** übernommen, weil im
///    Entwurf bereits Positionen standen.
///
/// Der dritte Fall ist der, der ohne Satz nach einem Fehler der Anwendung
/// aussieht: Schritt 1 meldet „Rechnungspositionen erkannt: 2“, im Formular
/// steht aber die selbst getippte Zeile. Beide Aussagen sind richtig, und
/// genau deshalb muss die zweite dazugesagt werden.
/// </summary>
public static class PrefillNotice
{
    /// <summary>
    /// Der Schlusssatz. Er verspricht ausdrücklich nicht mehr, dass sich
    /// „jeder Wert überschreiben“ lasse – das stimmte nicht, denn die Summen
    /// werden gerechnet und nicht getippt. Ein Satz, der mehr zusagt als die
    /// Anwendung hält, ist schlechter als gar keiner.
    /// </summary>
    private const string Closing =
        "Bitte prüfen Sie die vorausgefüllten Angaben. "
        + "Bearbeitbare Werte können Sie jederzeit ändern.";

    /// <summary>
    /// Beschreibt eine Vorbefüllung. Leer, wenn nichts zu berichten ist –
    /// dann zeigt die Oberfläche den Hinweis gar nicht erst an.
    /// </summary>
    public static string Describe(PrefillSummary? summary)
    {
        if (summary is null)
        {
            return string.Empty;
        }

        string[] parts =
        [
            .. Fields(summary),
            .. TakenLines(summary),
            .. SkippedLines(summary),
            .. AllowancesAndCharges(summary),
            .. Prepayments(summary),
            .. Kind(summary),
        ];

        if (parts.Length == 0)
        {
            return string.Empty;
        }

        return string.Join(
            " ", [.. parts, .. DueDate(summary), .. Exemption(summary), .. MissingUnits(summary), .. Uncertain(summary), Closing]);
    }

    private static IEnumerable<string> Fields(PrefillSummary summary)
    {
        if (summary.FilledFields == 0)
        {
            yield break;
        }

        yield return $"{Plural.Count(summary.FilledFields, "Feld", "Felder")} "
            + $"{Plural.Word(summary.FilledFields, "wurde", "wurden")} aus der PDF vorausgefüllt.";
    }

    /// <summary>
    /// Positionen zählen als Positionen, nie als Felder. Eine Position trägt
    /// sieben fachliche Werte; sie als sieben ausgefüllte Felder zu zählen
    /// behauptete eine Arbeitsersparnis, die es so nicht gab, und machte die
    /// Zahl der Felder unbrauchbar.
    /// </summary>
    private static IEnumerable<string> TakenLines(PrefillSummary summary)
    {
        if (summary.FilledLines == 0)
        {
            yield break;
        }

        yield return Plural.Count(
            summary.FilledLines, "Rechnungsposition", "Rechnungspositionen")
            + $" {Plural.Word(summary.FilledLines, "wurde", "wurden")} übernommen.";
    }

    /// <summary>
    /// Der Grund gehört in den Satz. „Wurden nicht übernommen“ allein liest
    /// sich wie ein Fehlschlag der Erkennung; tatsächlich ist es eine
    /// Schutzregel, und der Anwender kann sie kennen.
    /// </summary>
    private static IEnumerable<string> SkippedLines(PrefillSummary summary)
    {
        if (summary.SkippedExistingLines == 0)
        {
            yield break;
        }

        yield return $"{summary.SkippedExistingLines} erkannte "
            + Plural.Word(summary.SkippedExistingLines, "Rechnungsposition", "Rechnungspositionen")
            + $" {Plural.Word(summary.SkippedExistingLines, "wurde", "wurden")} nicht übernommen, "
            + "weil bereits Positionen erfasst sind.";
    }

    /// <summary>
    /// Rabatt und Zuschläge ändern die ganze Rechnung und stehen in einer
    /// eigenen Tabelle, die sonst nicht da ist.
    /// </summary>
    private static IEnumerable<string> AllowancesAndCharges(PrefillSummary summary)
    {
        if (summary.FilledAllowancesAndCharges is > 0 and int filled)
        {
            yield return Plural.Count(filled, "Rabatt oder Zuschlag", "Rabatte und Zuschläge")
                + $" auf die ganze Rechnung {Plural.Word(filled, "wurde", "wurden")} übernommen.";
        }

        if (summary.SkippedAllowancesAndCharges is > 0 and int skipped)
        {
            yield return $"{skipped} "
                + Plural.Word(skipped, "erkannter Rabatt oder Zuschlag", "erkannte Rabatte und Zuschläge")
                + $" {Plural.Word(skipped, "wurde", "wurden")} nicht übernommen, "
                + "weil bereits einer erfasst ist.";
        }
    }

    /// <summary>
    /// Anzahlungen verändern den Zahlbetrag. Woher Netto und Steuer stammen
    /// oder dass sie fehlen, muss der Anwender wissen.
    /// </summary>
    private static IEnumerable<string> Prepayments(PrefillSummary summary)
    {
        if (summary.FilledPrepayments is > 0 and int filled)
        {
            yield return Plural.Count(filled, "Anzahlung", "Anzahlungen")
                + $" {Plural.Word(filled, "wurde", "wurden")} übernommen.";
        }

        if (summary.CalculatedPrepayments > 0)
        {
            yield return "Netto und Steuer der "
                + Plural.Word(summary.CalculatedPrepayments, "Anzahlung", "Anzahlungen")
                + " sind aus dem Bruttobetrag berechnet. Bitte vergleichen Sie sie mit der "
                + "Anzahlungsrechnung.";
        }

        if (summary.IncompletePrepayments is > 0 and int incomplete)
        {
            yield return $"Bei {Plural.Count(incomplete, "Anzahlung", "Anzahlungen")} "
                + "fehlt der Steuersatz. Bitte tragen Sie ihn ein.";
        }

        if (summary.SkippedPrepayments is > 0 and int skipped)
        {
            yield return $"{skipped} "
                + Plural.Word(skipped, "erkannte Anzahlung", "erkannte Anzahlungen")
                + $" {Plural.Word(skipped, "wurde", "wurden")} nicht übernommen, "
                + "weil bereits eine erfasst ist.";
        }
    }

    private static IEnumerable<string> Kind(PrefillSummary summary)
    {
        if (summary.KindUnclear)
        {
            yield return "Die Überschrift nennt Storno, Korrektur oder Gutschrift, die Beträge passen "
                + "aber nicht eindeutig dazu. Bitte wählen Sie die Art der Rechnung aus.";
        }
    }

    /// <summary>
    /// Ein berechnetes Datum steht so nicht in der Rechnung. Der Anwender muss
    /// sehen, woraus es entstanden ist.
    /// </summary>
    private static IEnumerable<string> DueDate(PrefillSummary summary)
    {
        if (summary.DueDateSource is { } source)
        {
            yield return $"Das Fälligkeitsdatum ist aus „{source}“ berechnet.";
        }

        if (summary.DueDateConflict is { } conflict)
        {
            yield return $"Das gedruckte Fälligkeitsdatum passt nicht zu „{conflict}“. Bitte prüfen Sie es.";
        }
    }

    /// <summary>
    /// Die Befreiung ändert die ganze Rechnung. Woher sie kommt, gehört
    /// deshalb in den Satz; ob sie zutrifft, weiß nur der Anwender.
    /// </summary>
    private static IEnumerable<string> Exemption(PrefillSummary summary)
    {
        if (summary.Exemption == VatCategory.Exempt)
        {
            yield return "Die Steuerbefreiung stammt aus dem Hinweis auf § 19 UStG. "
                + "Bitte prüfen Sie, ob sie zutrifft.";
        }
        else if (summary.Exemption is { } category)
        {
            yield return $"Die Steuerkategorie „{category.ToDisplayText()}“ stammt aus einem Hinweis in der Rechnung. "
                + "Bitte prüfen Sie, ob sie zutrifft.";
        }

        if (summary.OpenVatCategories == 1)
        {
            yield return "Bei 1 Position mit 0 % Steuer nennt die Rechnung keinen eindeutigen Grund. "
                + "Bitte wählen Sie die Steuerkategorie.";
        }
        else if (summary.OpenVatCategories > 1)
        {
            yield return $"Bei {summary.OpenVatCategories} Positionen mit 0 % Steuer nennt die Rechnung keinen "
                + "eindeutigen Grund. Bitte wählen Sie die Steuerkategorie; die erste Auswahl gilt für alle "
                + "noch offenen Positionen.";
        }
    }

    /// <summary>
    /// Fehlende Mengeneinheiten gehören ausdrücklich in den Satz.
    ///
    /// Diese Positionen sind übernommen, ihr Einheitenfeld ist aber leer –
    /// weil die Rechnung keine Einheit nennt. Ohne diesen Hinweis stünde der
    /// Anwender vor leeren Feldern und hielte das für einen Fehler der
    /// Anwendung. Es ist keiner, und die Lücke ist mit einem Handgriff
    /// geschlossen.
    ///
    /// Gezählt werden nur übernommene Positionen. Eine Tabelle, die wegen
    /// bereits erfasster Benutzerarbeit gar nicht übernommen wurde, hat im
    /// Entwurf auch keine leere Einheit.
    /// </summary>
    private static IEnumerable<string> MissingUnits(PrefillSummary summary)
    {
        if (summary.LinesMissingUnit == 0)
        {
            yield break;
        }

        yield return $"Bei {Plural.Count(summary.LinesMissingUnit, "Position", "Positionen")} "
            + $"fehlt die Mengeneinheit. Bitte ergänzen Sie "
            + $"{Plural.Word(summary.LinesMissingUnit, "sie", "diese")}.";
    }

    private static IEnumerable<string> Uncertain(PrefillSummary summary)
    {
        if (summary.UncertainFields.Count == 0)
        {
            yield break;
        }

        yield return $"Bitte prüfen Sie besonders: {string.Join(", ", summary.UncertainFields)}.";
    }
}
