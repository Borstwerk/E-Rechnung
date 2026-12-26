using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Settings;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Die dauerhaft gespeicherten Vorgaben: Firmenangaben, Bankverbindung und
/// Standardtexte.
///
/// Zwei Zusagen gelten hier ausdrücklich:
///
/// - **Kein stilles Speichern.** Gespeichert wird nur auf Knopfdruck. Bank- und
///   Steuerdaten sollen nicht unbemerkt auf der Platte landen.
/// - **Die IBAN wird unter Windows per DPAPI geschützt.** Steht DPAPI nicht
///   zur Verfügung, wird sie **gar nicht** gespeichert, statt im Klartext.
///   Der Hinweistext sagt das dem Anwender.
/// </summary>
public sealed partial class SettingsViewModel(ISettingsStore store) : ObservableObject
{
    private readonly ISettingsStore _store = store;

    [ObservableProperty] private string _sellerName = string.Empty;
    [ObservableProperty] private string _sellerStreet = string.Empty;
    [ObservableProperty] private string _sellerPostalCode = string.Empty;
    [ObservableProperty] private string _sellerCity = string.Empty;
    [ObservableProperty] private string _sellerCountry = "DE";
    [ObservableProperty] private string _sellerEmail = string.Empty;
    [ObservableProperty] private string _sellerContactName = string.Empty;
    [ObservableProperty] private string _sellerContactPhone = string.Empty;
    [ObservableProperty] private string _sellerVatId = string.Empty;
    [ObservableProperty] private string _sellerTaxNumber = string.Empty;

    /// <summary>
    /// Registerkennung (BT-30). Sie identifiziert den Rechnungssteller nach
    /// BR-CO-26 ebenso wie die USt-IdNr. und gehört zum Firmenstamm.
    ///
    /// Die Verkäuferkennung (BT-29) steht bewusst nicht hier: Sie gilt nur
    /// gegenüber einem bestimmten Kunden und wird je Rechnung eingetragen.
    /// </summary>
    [ObservableProperty] private string _sellerLegalRegistrationId = string.Empty;
    [ObservableProperty] private string _bankAccountHolder = string.Empty;
    [ObservableProperty] private string _bankIban = string.Empty;
    [ObservableProperty] private string _bankBic = string.Empty;
    [ObservableProperty] private string _defaultCurrency = "EUR";
    [ObservableProperty] private int _defaultPaymentTermDays = 14;
    [ObservableProperty] private string _defaultPaymentTerms = string.Empty;
    [ObservableProperty] private string _defaultEmailSubject = string.Empty;
    [ObservableProperty] private string _defaultEmailBody = string.Empty;
    [ObservableProperty] private string _lastOutputDirectory = string.Empty;

    /// <summary>Nach längerer Zeit an neue Versionen erinnern (ER-060-UPD-01)?</summary>
    [ObservableProperty] private bool _remindOfNewVersions = true;

    /// <summary>Die gemerkten Tabellenaufbauten (ER-060-TAB-01).</summary>
    public ObservableCollection<TableLayoutRow> TableLayoutRows { get; } = [];

    public bool HasTableLayouts => TableLayoutRows.Count > 0;

    public bool HasNoTableLayouts => !HasTableLayouts;

    /// <summary>Die gemerkten Käufer (ER-070-KAE-01).</summary>
    public ObservableCollection<RememberedBuyerRow> BuyerRows { get; } = [];

    public bool HasBuyers => BuyerRows.Count > 0;

    public bool HasNoBuyers => !HasBuyers;

    /// <summary>
    /// Fragt nach, ob wirklich alle Käufer gelöscht werden sollen. Setzt das
    /// Fenster, denn ein Dialog braucht WPF.
    /// </summary>
    public Func<int, bool>? ConfirmDeletingBuyers { get; set; }

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>Auswahlliste der Währungen.</summary>
    public static IReadOnlyList<CodeChoice> Currencies { get; } =
        [.. CurrencyCodeList.All.Select(e => new CodeChoice(e.Code, e.Name))];

    /// <summary>Auswahlliste der Länder.</summary>
    public static IReadOnlyList<CodeChoice> Countries { get; } =
        [.. CountryCodeList.All.Select(e => new CodeChoice(e.Code, e.Name))];

    /// <summary>Kann die IBAN auf diesem System geschützt abgelegt werden?</summary>
    public bool SupportsProtectedStorage => _store.SupportsProtectedStorage;

    /// <summary>Hinweis zum Umgang mit der IBAN auf diesem System.</summary>
    public string BankStorageHint => SupportsProtectedStorage
        ? "Die IBAN wird mit dem Windows-Datenschutz (DPAPI) verschlüsselt abgelegt und "
          + "ist nur unter Ihrem Benutzerkonto lesbar."
        : "Auf diesem System steht der Windows-Datenschutz (DPAPI) nicht zur Verfügung. "
          + "Die IBAN wird deshalb bewusst NICHT gespeichert – sie muss je Rechnung erfasst werden.";

    /// <summary>Lädt die gespeicherten Vorgaben.</summary>
    [RelayCommand]
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            CompanyTemplate template = await _store.LoadTemplateAsync(cancellationToken)
                .ConfigureAwait(true);

            ApplicationSettings settings = await _store.LoadSettingsAsync(cancellationToken)
                .ConfigureAwait(true);

            IReadOnlyList<TableLayout> layouts = await _store.LoadTableLayoutsAsync(cancellationToken)
                .ConfigureAwait(true);

            Apply(template);
            Show(layouts);
            RemindOfNewVersions = settings.RemindOfNewVersions;
            Show(await _store.LoadBuyersAsync(cancellationToken).ConfigureAwait(true));
            StatusMessage = string.Empty;
        }
        catch (IOException exception)
        {
            StatusMessage = "Die gespeicherten Vorgaben konnten nicht gelesen werden. "
                            + "Die Felder bleiben leer; Speichern legt sie neu an. "
                            + $"Technische Angabe: {exception.Message}";
        }
    }

    /// <summary>Speichert die Vorgaben.</summary>
    [RelayCommand]
    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _store.SaveTemplateAsync(ToTemplate(), cancellationToken).ConfigureAwait(true);

            // Frisch gelesen, damit die übrigen Einstellungen erhalten bleiben.
            ApplicationSettings settings = await _store.LoadSettingsAsync(cancellationToken)
                .ConfigureAwait(true);
            await _store
                .SaveSettingsAsync(
                    settings with { RemindOfNewVersions = RemindOfNewVersions }, cancellationToken)
                .ConfigureAwait(true);

            StatusMessage = SupportsProtectedStorage
                ? "Die Vorgaben wurden gespeichert."
                : "Die Vorgaben wurden gespeichert – ohne die IBAN, siehe Hinweis oben.";
        }
        catch (IOException exception)
        {
            StatusMessage = "Die Vorgaben konnten nicht gespeichert werden. "
                            + $"Technische Angabe: {exception.Message}";
        }
    }

    /// <summary>
    /// Löscht einen gemerkten Aufbau sofort. Er lässt sich beim nächsten
    /// Zuordnen jederzeit neu merken.
    /// </summary>
    [RelayCommand]
    public async Task DeleteTableLayoutAsync(TableLayoutRow row, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            IReadOnlyList<TableLayout> layouts = await _store.LoadTableLayoutsAsync(cancellationToken)
                .ConfigureAwait(true);
            IReadOnlyList<TableLayout> remaining = TableLayouts.Remove(layouts, row.Layout);

            await _store.SaveTableLayoutsAsync(remaining, cancellationToken).ConfigureAwait(true);
            Show(remaining);
            StatusMessage = "Der gemerkte Aufbau wurde gelöscht.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusMessage = "Der gemerkte Aufbau konnte nicht gelöscht werden. "
                            + $"Technische Angabe: {exception.Message}";
        }
    }

    private void Show(IReadOnlyList<TableLayout> layouts)
    {
        TableLayoutRows.Clear();

        foreach (TableLayout layout in layouts)
        {
            TableLayoutRows.Add(new TableLayoutRow(layout));
        }

        OnPropertyChanged(nameof(HasTableLayouts));
        OnPropertyChanged(nameof(HasNoTableLayouts));
    }

    /// <summary>Löscht einen gemerkten Käufer sofort.</summary>
    [RelayCommand]
    public async Task DeleteBuyerAsync(RememberedBuyerRow row, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(row);

        await KeepBuyersAsync(
            buyers => RememberedBuyers.Remove(buyers, row.Buyer),
            "Der gemerkte Käufer wurde gelöscht.",
            cancellationToken).ConfigureAwait(true);
    }

    /// <summary>Löscht alle gemerkten Käufer sofort, nach einer Rückfrage.</summary>
    [RelayCommand]
    public async Task DeleteAllBuyersAsync(CancellationToken cancellationToken = default)
    {
        if (ConfirmDeletingBuyers?.Invoke(BuyerRows.Count) != true)
        {
            return;
        }

        await KeepBuyersAsync(_ => [], "Alle gemerkten Käufer wurden gelöscht.", cancellationToken)
            .ConfigureAwait(true);
    }

    private async Task KeepBuyersAsync(
        Func<IReadOnlyList<RememberedBuyer>, IReadOnlyList<RememberedBuyer>> keep,
        string message,
        CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<RememberedBuyer> remaining = keep(
                await _store.LoadBuyersAsync(cancellationToken).ConfigureAwait(true));

            await _store.SaveBuyersAsync(remaining, cancellationToken).ConfigureAwait(true);
            Show(remaining);
            StatusMessage = message;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusMessage = "Die gemerkten Käufer konnten nicht gelöscht werden. "
                            + $"Technische Angabe: {exception.Message}";
        }
    }

    private void Show(IReadOnlyList<RememberedBuyer> buyers)
    {
        BuyerRows.Clear();

        foreach (RememberedBuyer buyer in buyers.OrderBy(buyer => buyer.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            BuyerRows.Add(new RememberedBuyerRow(buyer));
        }

        OnPropertyChanged(nameof(HasBuyers));
        OnPropertyChanged(nameof(HasNoBuyers));
    }

    /// <summary>Setzt alle Felder auf den Auslieferungszustand zurück.</summary>
    [RelayCommand]
    public void Reset()
    {
        Apply(new CompanyTemplate());
        RemindOfNewVersions = new ApplicationSettings().RemindOfNewVersions;
        StatusMessage = "Die Felder wurden zurückgesetzt. Erst 'Speichern' übernimmt das dauerhaft.";
    }

    private void Apply(CompanyTemplate template)
    {
        SellerName = template.SellerName ?? string.Empty;
        SellerStreet = template.SellerStreet ?? string.Empty;
        SellerPostalCode = template.SellerPostalCode ?? string.Empty;
        SellerCity = template.SellerCity ?? string.Empty;
        SellerCountry = template.SellerCountry ?? "DE";
        SellerEmail = template.SellerEmail ?? string.Empty;
        SellerContactName = template.SellerContactName ?? string.Empty;
        SellerContactPhone = template.SellerContactPhone ?? string.Empty;
        SellerVatId = template.SellerVatId ?? string.Empty;
        SellerTaxNumber = template.SellerTaxNumber ?? string.Empty;
        SellerLegalRegistrationId = template.SellerLegalRegistrationId ?? string.Empty;
        BankAccountHolder = template.BankAccountHolder ?? string.Empty;
        BankIban = template.BankIban ?? string.Empty;
        BankBic = template.BankBic ?? string.Empty;
        DefaultCurrency = template.DefaultCurrency ?? "EUR";
        DefaultPaymentTermDays = template.DefaultPaymentTermDays;
        DefaultPaymentTerms = template.DefaultPaymentTerms ?? string.Empty;
        DefaultEmailSubject = template.DefaultEmailSubject ?? string.Empty;
        DefaultEmailBody = template.DefaultEmailBody ?? string.Empty;
        LastOutputDirectory = template.LastOutputDirectory ?? string.Empty;
    }

    private CompanyTemplate ToTemplate() => new()
    {
        SellerName = Blank(SellerName),
        SellerStreet = Blank(SellerStreet),
        SellerPostalCode = Blank(SellerPostalCode),
        SellerCity = Blank(SellerCity),
        SellerCountry = Blank(SellerCountry),
        SellerEmail = Blank(SellerEmail),
        SellerContactName = Blank(SellerContactName),
        SellerContactPhone = Blank(SellerContactPhone),
        SellerVatId = Blank(SellerVatId),
        SellerTaxNumber = Blank(SellerTaxNumber),
        SellerLegalRegistrationId = Blank(SellerLegalRegistrationId),
        BankAccountHolder = Blank(BankAccountHolder),
        BankIban = Blank(BankIban),
        BankBic = Blank(BankBic),
        DefaultCurrency = Blank(DefaultCurrency),
        DefaultPaymentTermDays = DefaultPaymentTermDays,
        DefaultPaymentTerms = Blank(DefaultPaymentTerms),
        DefaultEmailSubject = Blank(DefaultEmailSubject),
        DefaultEmailBody = Blank(DefaultEmailBody),
        LastOutputDirectory = Blank(LastOutputDirectory),
    };

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>
/// Ein gemerkter Käufer in den Einstellungen. Kein Record, aus demselben Grund
/// wie bei <see cref="BatchRow"/>.
/// </summary>
public sealed class RememberedBuyerRow(RememberedBuyer buyer)
{
    public RememberedBuyer Buyer { get; } = buyer;

    public string Place => $"{Buyer.PostalCode} {Buyer.City}".TrimEnd();

    public string DeleteText => $"Käufer {Buyer.Name}, {Place} löschen";

    public override string ToString() => $"{Buyer.Name}, {Place}";
}

/// <summary>
/// Ein gemerkter Tabellenaufbau in den Einstellungen. Kein Record, aus
/// demselben Grund wie bei <see cref="BatchRow"/>.
/// </summary>
public sealed class TableLayoutRow(TableLayout layout)
{
    public TableLayout Layout { get; } = layout;

    public string Headings => Layout.HeadingText;

    public string SavedOnText => $"Gemerkt am {Layout.SavedOn:dd.MM.yyyy}";

    public string DeleteText => $"Aufbau {Layout.HeadingText} löschen";

    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => Headings;
}
