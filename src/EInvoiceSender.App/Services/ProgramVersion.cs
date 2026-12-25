using System.Diagnostics;
using System.Reflection;

namespace EInvoiceSender.App.Services;

/// <summary>Die Versionsnummer, wie sie der Anwender zu sehen bekommt.</summary>
internal static class ProgramVersion
{
    /// <summary>
    /// Liest die Fassungsnummer aus der Programmdatei.
    ///
    /// Bevorzugt wird die Informationsfassung, weil dort bei einem Bau aus
    /// der Versionsverwaltung auch der Zusatz steht. Fehlt sie – etwa in
    /// einem Testlauf ohne gesetzte Fassung –, wird die Dateifassung
    /// genommen; fehlt auch die, bleibt eine ehrliche Auskunft statt einer
    /// erfundenen Nummer.
    /// </summary>
    public static string Text { get; } = Read();

    private static string Read()
    {
        Assembly assembly = typeof(ProgramVersion).Assembly;

        string? informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informational))
        {
            // Bei einem Bau aus der Versionsverwaltung hängt .NET den
            // Commit-Hash mit einem Pluszeichen an. Für den Anwender ist er
            // ohne Wert.
            int plus = informational.IndexOf('+', StringComparison.Ordinal);

            return plus > 0 ? informational[..plus] : informational;
        }

        string? file = FileVersionInfo
            .GetVersionInfo(assembly.Location).FileVersion;

        return string.IsNullOrWhiteSpace(file) ? "unbekannt" : file;
    }
}
