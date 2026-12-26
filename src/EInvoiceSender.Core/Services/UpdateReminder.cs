using System.Globalization;

namespace EInvoiceSender.Core.Services;

/// <summary>
/// Erinnert daran, dass es nach längerer Zeit eine neuere Version geben könnte
/// (ER-060-UPD-01).
///
/// **Ohne Internet.** Verglichen wird nur das Veröffentlichungsdatum dieser
/// Version mit der Uhr des Rechners. Der Hinweis kann deshalb nicht wissen, ob
/// es eine neue Version gibt, und sagt das auch so.
/// </summary>
public sealed class UpdateReminder
{
    /// <summary>Älter als so viele Tage muss die Version sein.</summary>
    public const int ReminderAgeDays = 90;

    /// <summary>So lange bleibt der Hinweis nach „Später“ ausgeblendet.</summary>
    public const int PostponeDays = 30;

    private readonly ISettingsStore _store;
    private readonly IClock _clock;
    private readonly DateOnly? _released;

    /// <param name="released">
    /// Veröffentlichungsdatum dieser Version. Ohne Angabe gibt es keinen Hinweis.
    /// </param>
    public UpdateReminder(ISettingsStore store, IClock clock, DateOnly? released)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _released = released;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.Now.DateTime);

    /// <summary>Liefert den Hinweistext oder <c>null</c>, wenn nichts zu sagen ist.</summary>
    public async Task<string?> GetMessageAsync(CancellationToken cancellationToken = default)
    {
        // Liegt die Uhr vor der Veröffentlichung, ist das Alter negativ und
        // der Hinweis bleibt aus.
        if (_released is not { } released || DaysBetween(released, Today) <= ReminderAgeDays)
        {
            return null;
        }

        ApplicationSettings settings = await _store.LoadSettingsAsync(cancellationToken).ConfigureAwait(false);

        return settings.RemindOfNewVersions && !IsPostponed(settings.UpdateReminderPostponedOn)
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"Diese Version ist vom {released:dd.MM.yyyy}. Vielleicht gibt es inzwischen eine neuere.")
            : null;
    }

    /// <summary>Blendet den Hinweis für <see cref="PostponeDays"/> Tage aus.</summary>
    public async Task PostponeAsync(CancellationToken cancellationToken = default)
    {
        ApplicationSettings settings = await _store.LoadSettingsAsync(cancellationToken).ConfigureAwait(false);

        await _store
            .SaveSettingsAsync(settings with { UpdateReminderPostponedOn = Today }, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Ein „Später“ aus der Zukunft stammt von einer falsch gestellten Uhr und
    /// zählt nicht. Sonst bliebe der Hinweis womöglich jahrelang aus.
    /// </summary>
    private bool IsPostponed(DateOnly? postponedOn)
        => postponedOn is { } day && DaysBetween(day, Today) is >= 0 and < PostponeDays;

    private static int DaysBetween(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber;
}
