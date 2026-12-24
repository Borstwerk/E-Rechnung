using EInvoiceSender.Core.Services;

namespace EInvoiceSender.App.Presentation;

/// <summary>
/// Beschreibt die eingesetzten Prüfwerkzeuge für die Anzeige, jeweils mit dem
/// Hinweis, ob sie tatsächlich gelaufen sind. Ein nicht ausgeführter
/// Referenzvalidator darf nie wie ein bestandener aussehen.
/// </summary>
internal static class ValidatorDisplayFormatter
{
    /// <summary>
    /// Liefert eine Zeile je Prüfwerkzeug. Ist keines eingerichtet, steht genau
    /// das da – mit demselben Wortlaut wie im Prüfbericht.
    /// </summary>
    public static IReadOnlyList<string> Describe(IReadOnlyList<ValidatorInfo> validators)
    {
        ArgumentNullException.ThrowIfNull(validators);

        if (validators.Count == 0)
        {
            return
            [
                "Es war kein externer Validator eingerichtet. "
                + "Die Datei wurde nur mit den eingebauten Prüfungen kontrolliert.",
            ];
        }

        return [.. validators.Select(v => v.WasExecuted
            ? $"{v.Name} {v.Version}: ausgeführt"
            : $"{v.Name}: NICHT AUSGEFÜHRT{(v.Note is null ? string.Empty : $" – {v.Note}")}")];
    }
}
