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
}
