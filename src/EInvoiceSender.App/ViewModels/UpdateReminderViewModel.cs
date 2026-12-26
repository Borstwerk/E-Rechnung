using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EInvoiceSender.Core.Services;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Der Hinweis im Hauptfenster, dass es eine neuere Version geben könnte
/// (ER-060-UPD-01). Wann er erscheint, entscheidet <see cref="UpdateReminder"/>.
/// </summary>
public sealed partial class UpdateReminderViewModel(UpdateReminder reminder, IShellService shellService)
    : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    private string _message = string.Empty;

    /// <summary>Steht der Hinweis im Fenster?</summary>
    public bool IsVisible => Message.Length > 0;

    /// <summary>Beim Start und nach dem Schließen der Einstellungen aufrufen.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
        => Message = await reminder.GetMessageAsync(cancellationToken).ConfigureAwait(true) ?? string.Empty;

    /// <summary>Öffnet dieselbe Seite wie das Fenster „Über …“ im Browser.</summary>
    [RelayCommand]
    private Task LookAsync() => shellService.OpenUriAsync(ProjectLinks.LatestRelease);

    /// <summary>
    /// Blendet den Hinweis aus. Lässt sich das nicht speichern, kommt er beim
    /// nächsten Start wieder – kein Grund für eine Störungsmeldung.
    /// </summary>
    [RelayCommand]
    private async Task PostponeAsync()
    {
        Message = string.Empty;

        try
        {
            await reminder.PostponeAsync().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
