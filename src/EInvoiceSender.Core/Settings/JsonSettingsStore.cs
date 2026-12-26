using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using Microsoft.Extensions.Logging;

namespace EInvoiceSender.Core.Settings;

/// <summary>
/// Speichert Vorlage und Einstellungen als JSON im lokalen Anwendungsdatenordner
/// des Benutzers.
///
/// **Schutz sensibler Werte:** Die IBAN ist die einzige wirklich schutzwürdige
/// Angabe in der Vorlage. Sie und die gemerkten Käufer werden unter Windows mit
/// DPAPI im Geltungsbereich des angemeldeten Benutzers verschlüsselt abgelegt,
/// sodass ein anderes Benutzerkonto auf demselben Rechner sie nicht lesen kann.
///
/// Auf Plattformen ohne DPAPI (Linux, macOS – im Produkt nicht vorgesehen, aber
/// in der Entwicklung und in Tests relevant) wird beides **nicht** gespeichert.
/// Es still im Klartext abzulegen wäre die schlechtere Wahl:
/// <see cref="SupportsProtectedStorage"/> meldet den Zustand, und die
/// Oberfläche weist darauf hin.
///
/// **Kennwörter werden grundsätzlich nicht gespeichert** – weder geschützt
/// noch ungeschützt. Die Anwendung braucht keine.
/// </summary>
public sealed partial class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Zusatz, an dem ein geschützter Wert erkennbar ist.</summary>
    private const string ProtectedPrefix = "dpapi:";

    private readonly ILogger<JsonSettingsStore> _logger;
    private readonly string _directory;
    private readonly IValueProtection _protection;

    public JsonSettingsStore(ILogger<JsonSettingsStore> logger, string? directory = null)
        : this(logger, directory, new WindowsValueProtection())
    {
    }

    /// <summary>Für Tests, die ohne Windows auskommen müssen.</summary>
    internal JsonSettingsStore(
        ILogger<JsonSettingsStore> logger, string? directory, IValueProtection protection)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _protection = protection;

        _directory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EInvoiceSender");
    }

    /// <inheritdoc />
    public bool SupportsProtectedStorage => _protection.IsAvailable;

    private string TemplatePath => Path.Combine(_directory, "firmenvorlage.json");

    private string SettingsPath => Path.Combine(_directory, "einstellungen.json");

    private string BuyersPath => Path.Combine(_directory, "kaeufer.json");

    private string TableLayoutsPath => Path.Combine(_directory, "tabellenaufbau.json");

    /// <inheritdoc />
    public async Task<CompanyTemplate> LoadTemplateAsync(CancellationToken cancellationToken = default)
    {
        CompanyTemplate? template = await ReadAsync<CompanyTemplate>(TemplatePath, cancellationToken)
            .ConfigureAwait(false);

        if (template is null)
        {
            return new CompanyTemplate();
        }

        return template with { BankIban = Unprotect(template.BankIban) };
    }

    /// <inheritdoc />
    public Task SaveTemplateAsync(
        CompanyTemplate companyTemplate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(companyTemplate);

        CompanyTemplate toStore = companyTemplate with { BankIban = Protect(companyTemplate.BankIban) };

        return WriteAsync(TemplatePath, toStore, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApplicationSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
        => await ReadAsync<ApplicationSettings>(SettingsPath, cancellationToken).ConfigureAwait(false)
           ?? new ApplicationSettings();

    /// <inheritdoc />
    public Task SaveSettingsAsync(
        ApplicationSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return WriteAsync(SettingsPath, settings, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TableLayout>> LoadTableLayoutsAsync(
        CancellationToken cancellationToken = default)
        => TableLayouts.Usable(
            await ReadAsync<List<TableLayout?>>(TableLayoutsPath, cancellationToken).ConfigureAwait(false));

    /// <inheritdoc />
    public Task SaveTableLayoutsAsync(
        IReadOnlyList<TableLayout> layouts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(layouts);

        return WriteAsync(TableLayoutsPath, layouts, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RememberedBuyer>> LoadBuyersAsync(
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(BuyersPath))
        {
            return [];
        }

        // Anders als bei den übrigen Dateien darf ein Lesefehler hier nicht
        // „leer“ bedeuten: Danach wird die ganze Liste neu geschrieben.
        string content = await File.ReadAllTextAsync(BuyersPath, cancellationToken).ConfigureAwait(false);

        try
        {
            // Nur Geschütztes zählt. Im Klartext hat die Anwendung nie einen
            // Käufer gespeichert.
            return JsonSerializer.Deserialize<ProtectedFile>(content, Options)?.Protected is { } value
                   && value.StartsWith(ProtectedPrefix, StringComparison.Ordinal)
                   && Unprotect(value) is { } json
                ? RememberedBuyers.Usable(JsonSerializer.Deserialize<List<RememberedBuyer?>>(json, Options))
                : [];
        }
        catch (JsonException exception)
        {
            LogReadFailed(_logger, SettingsArea(BuyersPath), exception.GetType().Name);

            return [];
        }
    }

    /// <inheritdoc />
    public Task SaveBuyersAsync(
        IReadOnlyList<RememberedBuyer> buyers, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(buyers);

        if (buyers.Count == 0)
        {
            if (File.Exists(BuyersPath))
            {
                File.Delete(BuyersPath);
            }

            return Task.CompletedTask;
        }

        // Alles zusammen geschützt: So verrät die Datei nicht einmal, wie
        // viele Käufer es sind.
        return Protect(JsonSerializer.Serialize(buyers, Options)) is { } value
            ? WriteAsync(BuyersPath, new ProtectedFile(value), cancellationToken)
            : throw new IOException("Geschützte Ablage ist auf diesem System nicht verfügbar.");
    }

    private async Task<T?> ReadAsync<T>(string path, CancellationToken cancellationToken)
        where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);

            return await JsonSerializer.DeserializeAsync<T>(stream, Options, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Eine beschädigte Einstellungsdatei darf den Programmstart nicht
            // verhindern. Der Benutzer beginnt dann mit leeren Vorgaben.
            LogReadFailed(_logger, SettingsArea(path), ex.GetType().Name);

            return null;
        }
    }

    private async Task WriteAsync<T>(string path, T value, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);

        // Atomar schreiben, damit ein Absturz während des Speicherns die
        // vorhandene Vorlage nicht zerstört.
        string temporaryPath = path + ".tmp";

        await using (var stream = new FileStream(
            temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
        {
            await JsonSerializer.SerializeAsync(stream, value, Options, cancellationToken)
                .ConfigureAwait(false);
        }

        File.Move(temporaryPath, path, overwrite: true);
    }

    /// <summary>
    /// Verschlüsselt einen Wert mit DPAPI. Ist das nicht möglich, wird der
    /// Wert verworfen statt im Klartext gespeichert.
    /// </summary>
    private string? Protect(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!_protection.IsAvailable)
        {
            LogProtectionUnavailable(_logger);

            return null;
        }

        try
        {
            return ProtectedPrefix + Convert.ToBase64String(_protection.Protect(Encoding.UTF8.GetBytes(value)));
        }
        catch (CryptographicException)
        {
            LogProtectionUnavailable(_logger);

            return null;
        }
    }

    /// <summary>Entschlüsselt einen zuvor geschützten Wert.</summary>
    private string? Unprotect(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!value.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
        {
            // Ein unverschlüsselter Wert kann aus einer älteren Fassung oder
            // einer von Hand bearbeiteten Datei stammen. Er wird übernommen,
            // beim nächsten Speichern aber geschützt abgelegt.
            return value;
        }

        if (!_protection.IsAvailable)
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(
                _protection.Unprotect(Convert.FromBase64String(value[ProtectedPrefix.Length..])));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            // Etwa nach einem Benutzerwechsel oder einer Neuinstallation.
            LogUnprotectFailed(_logger);

            return null;
        }
    }

    [LoggerMessage(
        EventId = 8001, Level = LogLevel.Warning,
        Message = "{SettingsArea} konnten nicht gelesen werden ({Reason}). Es werden Vorgaben verwendet.")]
    private static partial void LogReadFailed(ILogger logger, string settingsArea, string reason);

    [LoggerMessage(
        EventId = 8002, Level = LogLevel.Warning,
        Message = "Geschützte Ablage ist auf diesem System nicht verfügbar. Bankverbindung und Käufer werden nicht gespeichert.")]
    private static partial void LogProtectionUnavailable(ILogger logger);

    [LoggerMessage(
        EventId = 8003, Level = LogLevel.Warning,
        Message = "Ein geschützter Wert konnte nicht entschlüsselt werden und wurde verworfen.")]
    private static partial void LogUnprotectFailed(ILogger logger);

    private string SettingsArea(string path)
        => string.Equals(path, TemplatePath, StringComparison.Ordinal)
            ? "Firmenvorlage"
            : string.Equals(path, TableLayoutsPath, StringComparison.Ordinal)
                ? "Gemerkte Tabellenaufbauten"
                : string.Equals(path, BuyersPath, StringComparison.Ordinal)
                    ? "Gemerkte Käufer"
                    : "Anwendungseinstellungen";

    /// <summary>Der Inhalt der Datei mit den gemerkten Käufern.</summary>
    private sealed record ProtectedFile(string? Protected);
}
