using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Services;

namespace EInvoiceSender.Core.Settings;

/// <summary>
/// Füllt das Formular mit den gemerkten Angaben zum Käufer und nimmt sie
/// wieder heraus, sobald dort ein anderer Käufer steht (ER-070-KAE-01).
///
/// **Das Zurücknehmen ist der wichtigste Teil.** Eine Lieferantennummer darf
/// nie auf der Rechnung an jemand anderen landen. Nur was der Anwender selbst
/// geändert hat, bleibt stehen.
/// </summary>
public sealed partial class BuyerMemory : ObservableObject
{
    private static readonly Detail[] Details =
    [
        new(nameof(InvoiceDraft.BuyerCountry), "Land", d => d.BuyerCountry, (d, v) => d.BuyerCountry = v, b => b.Country),
        new(nameof(InvoiceDraft.BuyerVatId), "USt-IdNr.", d => d.BuyerVatId, (d, v) => d.BuyerVatId = v, b => b.VatId),
        new(nameof(InvoiceDraft.BuyerEmail), "E-Mail", d => d.BuyerEmail, (d, v) => d.BuyerEmail = v, b => b.Email),
        new(nameof(InvoiceDraft.SellerIdentifier), "Lieferantennummer",
            d => d.SellerIdentifier, (d, v) => d.SellerIdentifier = v, b => b.SupplierNumber),
        new(nameof(InvoiceDraft.BuyerReference), "Leitweg-ID",
            d => d.BuyerReference, (d, v) => d.BuyerReference = v, b => b.LeitwegId),
    ];

    private readonly InvoiceDraft _draft;
    private readonly ISettingsStore _store;
    private IReadOnlyList<RememberedBuyer> _buyers = [];
    private RememberedBuyer? _current;
    private bool _tickedByMatch;

    public BuyerMemory(InvoiceDraft draft, ISettingsStore store)
    {
        _draft = draft ?? throw new ArgumentNullException(nameof(draft));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _draft.PropertyChanged += OnDraftChanged;
    }

    /// <summary>
    /// Sollen die Angaben gemerkt werden? Von selbst angekreuzt ist das nur bei
    /// einem Käufer, der schon gemerkt ist.
    /// </summary>
    [ObservableProperty]
    private bool _isRequested;

    /// <summary>Worin die PDF von den gemerkten Angaben abweicht. Sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDifferences))]
    private string _differences = string.Empty;

    public bool HasDifferences => Differences.Length > 0;

    /// <summary>Lässt sich dieser Käufer merken?</summary>
    public bool CanRemember => Obstacle.Length == 0;

    /// <summary>Was gespeichert wird, oder warum es gerade nicht geht.</summary>
    public string Hint => CanRemember
        ? "Gemerkt werden Land, USt-IdNr., E-Mail, Lieferantennummer und Leitweg-ID, so wie sie auf dieser "
          + "Rechnung stehen. Gespeichert wird erst, wenn die E-Rechnung fertig ist, und nur geschützt auf "
          + "diesem Rechner."
        : Obstacle;

    private string Obstacle => true switch
    {
        _ when !_store.SupportsProtectedStorage
            => "Auf diesem Rechner lässt sich nichts geschützt speichern. Deshalb wird kein Käufer gemerkt.",
        _ when string.IsNullOrWhiteSpace(_draft.BuyerName) || string.IsNullOrWhiteSpace(_draft.BuyerPostalCode)
            => "Dafür müssen Name und Postleitzahl des Käufers eingetragen sein.",
        _ when !RememberedBuyers.HasRoomFor(_buyers, _draft.BuyerName, _draft.BuyerPostalCode)
            => $"Es sind schon {RememberedBuyers.MaximumCount} Käufer gemerkt. In den Einstellungen können Sie "
               + "einen löschen.",
        _ => string.Empty,
    };

    /// <summary>
    /// Liest die gemerkten Käufer frisch und füllt das Formular. Lassen sie
    /// sich nicht lesen, geht es ohne sie weiter.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _buyers = await _store.LoadBuyersAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _buyers = [];
        }

        Refresh();
    }

    /// <summary>
    /// Gleicht das Formular mit den gemerkten Käufern ab. Nach dem Vorbefüllen
    /// aus der PDF ruft das der Ablauf auf, danach jede Änderung an Name oder
    /// Postleitzahl.
    /// </summary>
    public void Refresh()
    {
        RememberedBuyer? match = RememberedBuyers.Find(_buyers, _draft.BuyerName, _draft.BuyerPostalCode);

        if (match != _current)
        {
            _draft.Prefill(Withdraw);
            _current = match;
            TickFor(match);
        }

        if (match is not null)
        {
            _draft.Prefill(draft => Fill(draft, match));
        }

        Differences = Describe(match);
        OnPropertyChanged(nameof(CanRemember));
        OnPropertyChanged(nameof(Hint));
    }

    /// <summary>
    /// Merkt sich den Käufer, wenn das gewünscht ist. Aufzurufen erst, wenn
    /// die E-Rechnung erzeugt ist. Liefert einen Satz, wenn es nicht ging.
    /// </summary>
    public async Task<string> SaveAsync(CancellationToken cancellationToken = default)
    {
        if (!IsRequested || !CanRemember)
        {
            return string.Empty;
        }

        try
        {
            // Frisch gelesen: Inzwischen kann in den Einstellungen gelöscht sein.
            _buyers = await _store.LoadBuyersAsync(cancellationToken).ConfigureAwait(true);

            if (!CanRemember)
            {
                return "Der Käufer wurde nicht gemerkt, die Liste ist voll.";
            }

            _buyers = RememberedBuyers.Remember(_buyers, FromDraft());
            await _store.SaveBuyersAsync(_buyers, cancellationToken).ConfigureAwait(true);

            return string.Empty;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return "Die Angaben zum Käufer konnten nicht gemerkt werden.";
        }
    }

    /// <summary>Vergisst alles zur bisherigen Rechnung, auch den Wunsch zu merken.</summary>
    public void Reset()
    {
        _current = null;
        _tickedByMatch = false;
        IsRequested = false;
        Refresh();
    }

    private void OnDraftChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_draft.IsPrefilling)
        {
            return;
        }

        if (e.PropertyName is nameof(InvoiceDraft.BuyerName) or nameof(InvoiceDraft.BuyerPostalCode))
        {
            Refresh();
        }
        else if (e.PropertyName is nameof(InvoiceDraft.Origins))
        {
            // Eine geänderte Angabe weicht nicht mehr ab, sie ist gewollt.
            Differences = Describe(_current);
        }
    }

    private void TickFor(RememberedBuyer? match)
    {
        if (match is not null)
        {
            _tickedByMatch |= !IsRequested;
            IsRequested = true;
        }
        else if (_tickedByMatch)
        {
            _tickedByMatch = false;
            IsRequested = false;
        }
    }

    private static void Withdraw(InvoiceDraft draft)
    {
        foreach (Detail detail in Details.Where(d => draft.OriginOf(d.Property) == FieldOrigin.Remembered))
        {
            detail.Set(draft, string.Empty);
            draft.MarkOrigin(detail.Property, FieldOrigin.Default);
        }
    }

    private static void Fill(InvoiceDraft draft, RememberedBuyer buyer)
    {
        foreach (Detail detail in Details)
        {
            if (detail.Remembered(buyer) is { } value
                && string.IsNullOrWhiteSpace(detail.Get(draft))
                && FieldOriginRules.CanReplace(draft.OriginOf(detail.Property), FieldOrigin.Remembered))
            {
                detail.Set(draft, value);
                draft.MarkOrigin(detail.Property, FieldOrigin.Remembered);
            }
        }
    }

    private string Describe(RememberedBuyer? buyer)
    {
        string[] differences = buyer is null
            ? []
            : [.. Details.Where(detail => Differs(detail, buyer)).Select(detail => $"{detail.Label} {detail.Remembered(buyer)}")];

        return differences.Length == 0
            ? string.Empty
            : $"Aus der PDF übernommen, gemerkt war etwas anderes: {string.Join(", ", differences)}. "
              + "Bitte prüfen Sie, was stimmt.";
    }

    private bool Differs(Detail detail, RememberedBuyer buyer)
        => detail.Remembered(buyer) is { } remembered
           && _draft.OriginOf(detail.Property) is FieldOrigin.DetectedUncertain or FieldOrigin.DetectedReliably
           && !RememberedBuyer.IsSameText(remembered, detail.Get(_draft));

    private RememberedBuyer FromDraft()
    {
        string reference = _draft.BuyerReference.Trim();

        return new RememberedBuyer
        {
            Name = _draft.BuyerName,
            PostalCode = _draft.BuyerPostalCode,
            City = _draft.BuyerCity,
            Country = _draft.BuyerCountry,
            VatId = _draft.BuyerVatId,
            Email = _draft.BuyerEmail,
            SupplierNumber = _draft.SellerIdentifier,

            // Eine Bestellnummer auf dieser Rechnung ersetzt keine gemerkte Leitweg-ID.
            LeitwegId = reference.Length == 0 || LeitwegId.IsValid(reference)
                ? reference
                : RememberedBuyers.Find(_buyers, _draft.BuyerName, _draft.BuyerPostalCode)?.LeitwegId,
        };
    }

    private sealed record Detail(
        string Property,
        string Label,
        Func<InvoiceDraft, string> Get,
        Action<InvoiceDraft, string> Set,
        Func<RememberedBuyer, string?> Remembered);
}
