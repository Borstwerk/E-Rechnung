using System.Diagnostics;
using System.Globalization;
using System.Reflection;

namespace EInvoiceSender.App.Services;

/// <summary>Versionsnummer und Veröffentlichungsdatum dieser Programmdatei.</summary>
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

    /// <summary>
    /// Tag der Veröffentlichung aus <c>Directory.Build.props</c>, oder
    /// <c>null</c>, wenn die Programmdatei keinen trägt.
    /// </summary>
    public static DateOnly? ReleaseDate { get; } = ReadReleaseDate();

    private static DateOnly? ReadReleaseDate()
    {
        string? value = typeof(ProgramVersion).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == nameof(ReleaseDate))?.Value;

        return DateOnly.TryParseExact(
            value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date
            : null;
    }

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
