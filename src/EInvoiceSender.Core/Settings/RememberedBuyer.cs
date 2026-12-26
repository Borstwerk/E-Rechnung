using System.Text.Json.Serialization;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.Core.Settings;

/// <summary>
/// Was sich die Anwendung auf Wunsch zu einem Käufer merkt (DEC-011).
///
/// Mehr als diese Angaben kommt nicht dazu: keine Beträge, Rechnungsnummern,
/// Positionen oder Dateinamen.
/// </summary>
public sealed record RememberedBuyer
{
    /// <summary>Name und Postleitzahl erkennen den Käufer wieder.</summary>
    public string Name { get; init; } = string.Empty;

    /// <inheritdoc cref="Name" />
    public string PostalCode { get; init; } = string.Empty;

    /// <summary>Nur für die Liste in den Einstellungen.</summary>
    public string? City { get; init; }

    public string? Country { get; init; }

    public string? VatId { get; init; }

    public string? Email { get; init; }

    /// <summary>Die Nummer, unter der dieser Käufer den Rechnungssteller führt (BT-29).</summary>
    public string? SupplierNumber { get; init; }

    /// <summary>
    /// Nur eine gültige Leitweg-ID. Eine andere Käuferreferenz gehört zur
    /// einzelnen Bestellung.
    /// </summary>
    public string? LeitwegId { get; init; }

    /// <summary>Gibt es außer Name und Anschrift etwas, das beim nächsten Mal hilft?</summary>
    [JsonIgnore]
    public bool HasDetails => Country is not null || VatId is not null || Email is not null
                              || SupplierNumber is not null || LeitwegId is not null;

    /// <summary>
    /// Ist das derselbe Käufer? Nur Groß- und Kleinschreibung und mehrfache
    /// Leerzeichen zählen nicht. Ähnlich genügt nicht.
    /// </summary>
    public bool IsSameAs(string? name, string? postalCode)
        => IsSameText(Name, name) && IsSameText(PostalCode, postalCode);

    /// <summary>Der Eintrag ohne Angaben, mit denen niemand etwas anfangen kann.</summary>
    internal RememberedBuyer Cleaned() => new()
    {
        Name = Clean(Name) ?? string.Empty,
        PostalCode = Clean(PostalCode) ?? string.Empty,
        City = Clean(City),
        Country = CountryCodeList.IsValid(Clean(Country)) ? Clean(Country) : null,
        VatId = Clean(VatId),
        Email = Clean(Email),
        SupplierNumber = Clean(SupplierNumber),
        LeitwegId = Models.LeitwegId.IsValid(Clean(LeitwegId)) ? Clean(LeitwegId) : null,
    };

    internal static bool IsSameText(string? first, string? second)
        => Clean(first) is { } value && string.Equals(value, Clean(second), StringComparison.OrdinalIgnoreCase);

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value)
            ? null
            : string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>Die gemerkten Käufer als Ganzes: Obergrenze, Wiederfinden, Ersetzen, Löschen.</summary>
public static class RememberedBuyers
{
    /// <summary>
    /// Mehr Käufer merkt sich die Anwendung nicht. Ist die Liste voll, löscht
    /// der Anwender selbst einen; von allein verschwindet keiner.
    /// </summary>
    public const int MaximumCount = 200;

    /// <summary>
    /// Was von einer gelesenen Datei brauchbar ist. Ein unvollständiger
    /// Eintrag zählt einfach nicht.
    /// </summary>
    public static IReadOnlyList<RememberedBuyer> Usable(IEnumerable<RememberedBuyer?>? buyers)
        => [.. (buyers ?? []).OfType<RememberedBuyer>().Select(buyer => buyer.Cleaned()).Where(IsUsable).Take(MaximumCount)];

    /// <summary>Der gemerkte Käufer mit diesem Namen und dieser Postleitzahl.</summary>
    public static RememberedBuyer? Find(
        IReadOnlyList<RememberedBuyer> buyers, string? name, string? postalCode)
        => buyers.FirstOrDefault(buyer => buyer.IsSameAs(name, postalCode));

    /// <summary>Passt der Käufer noch hinein? Ersetzen geht immer.</summary>
    public static bool HasRoomFor(IReadOnlyList<RememberedBuyer> buyers, string? name, string? postalCode)
    {
        ArgumentNullException.ThrowIfNull(buyers);

        return buyers.Count < MaximumCount || Find(buyers, name, postalCode) is not null;
    }

    /// <summary>
    /// Die Liste mit dem neuen Stand dieses Käufers. Ist nichts mehr
    /// auszufüllen, fällt er heraus.
    /// </summary>
    public static IReadOnlyList<RememberedBuyer> Remember(
        IReadOnlyList<RememberedBuyer> buyers, RememberedBuyer buyer)
    {
        ArgumentNullException.ThrowIfNull(buyer);

        if (!HasRoomFor(buyers, buyer.Name, buyer.PostalCode))
        {
            throw new InvalidOperationException("Es sind schon so viele Käufer gemerkt wie erlaubt.");
        }

        return Usable([.. Remove(buyers, buyer), buyer]);
    }

    /// <summary>Die Liste ohne diesen Käufer.</summary>
    public static IReadOnlyList<RememberedBuyer> Remove(
        IReadOnlyList<RememberedBuyer> buyers, RememberedBuyer buyer)
    {
        ArgumentNullException.ThrowIfNull(buyers);
        ArgumentNullException.ThrowIfNull(buyer);

        return [.. buyers.Where(existing => !existing.IsSameAs(buyer.Name, buyer.PostalCode))];
    }

    private static bool IsUsable(RememberedBuyer buyer)
        => buyer is { Name.Length: > 0, PostalCode.Length: > 0, HasDetails: true };
}
