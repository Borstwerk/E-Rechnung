using EInvoiceSender.Core.Text;

namespace EInvoiceSender.Core.Validation;

/// <summary>Der eine Satz unter dem Formular, der das Prüfergebnis zusammenfasst.</summary>
public static class FormStatusText
{
    public static string For(ValidationReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (report.HasErrors)
        {
            return $"{Plural.Count(report.ErrorCount, "Angabe", "Angaben")} "
                   + $"{Plural.Word(report.ErrorCount, "muss", "müssen")} noch korrigiert werden.";
        }

        return report.HasWarnings
            ? "Die E-Rechnung kann erzeugt werden. Bitte beachten Sie vorher "
              + $"{Plural.Count(report.WarningCount, "Warnung", "Warnungen")}."
            : "Die Angaben sind vollständig und in sich stimmig.";
    }
}
