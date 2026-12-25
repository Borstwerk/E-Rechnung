using EInvoiceSender.Core.Diagnostics;

namespace EInvoiceSender.Core.Services;

/// <summary>
/// Feste Adressen des Projekts. Sie werden nur auf Wunsch des Anwenders im
/// Browser geöffnet; die Anwendung selbst ruft sie nie ab (ER-035-UPD-01).
/// </summary>
public static class ProjectLinks
{
    /// <summary>
    /// Die Seite der neuesten Version. GitHub leitet von hier weiter, deshalb
    /// enthält die Adresse keine Versionsnummer.
    /// </summary>
    public static Uri LatestRelease { get; } =
        new("https://github.com/Borstwerk/E-Rechnung/releases/latest");

    /// <summary>
    /// Das leere Formular für eine Fehlermeldung (ER-041-REP-01). Vorbelegt
    /// sind nur Programm- und Windows-Version. Alles Weitere trägt der
    /// Anwender selbst ein, und er schickt das Formular selbst ab.
    /// </summary>
    public static Uri BugReport(string programVersion, Version windowsVersion)
    {
        ArgumentNullException.ThrowIfNull(programVersion);

        // Die drei Namen stehen so in der Auswahlliste des Formulars.
        string windows = ProblemReport.WindowsName(windowsVersion) switch
        {
            "11" => "Windows 11",
            "10" => "Windows 10",
            _ => "Andere / unbekannt",
        };

        return new Uri(
            "https://github.com/Borstwerk/E-Rechnung/issues/new?template=bug_report.yml"
            + $"&version={Uri.EscapeDataString(programVersion)}&windows={Uri.EscapeDataString(windows)}");
    }
}
