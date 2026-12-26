using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Settings;
using EInvoiceSender.Core.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Settings;

/// <summary>
/// Der Hinweis, dass es eine neuere Version geben könnte (ER-060-UPD-01). Er
/// richtet sich nur nach der Uhr und fragt nirgends nach.
/// </summary>
public sealed class UpdateReminderTests : IDisposable
{
    private static readonly DateOnly Released = new(2026, 12, 26);

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "BorstWerk-UpdateReminder-" + Guid.NewGuid().ToString("N"));

    private readonly FixedClock _clock = new();
    private readonly JsonSettingsStore _store;
    private readonly UpdateReminder _reminder;

    public UpdateReminderTests()
    {
        _store = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, _directory);
        _reminder = new UpdateReminder(_store, _clock, Released);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(89, false)]
    [InlineData(90, false)]
    [InlineData(91, true)]
    [InlineData(1000, true)]
    public async Task DerHinweisErscheintErstNachMehrAls90Tagen(int age, bool expected)
    {
        _clock.SetAge(age);

        Assert.Equal(expected, await _reminder.GetMessageAsync() is not null);
    }

    [Fact]
    public async Task DerHinweisNenntDasDatumUndBehauptetKeineNeueVersion()
    {
        _clock.SetAge(91);

        Assert.Equal(
            "Diese Version ist vom 26.12.2026. Vielleicht gibt es inzwischen eine neuere.",
            await _reminder.GetMessageAsync());
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(29, false)]
    [InlineData(30, true)]
    public async Task SpäterBlendetDenHinweisFür30TageAus(int daysLater, bool expected)
    {
        _clock.SetAge(100);
        await _reminder.PostponeAsync();

        _clock.SetAge(100 + daysLater);

        Assert.Equal(expected, await _reminder.GetMessageAsync() is not null);
    }

    [Fact]
    public async Task AbgeschaltetBleibtDerHinweisAus()
    {
        await _store.SaveSettingsAsync(new ApplicationSettings { RemindOfNewVersions = false });
        _clock.SetAge(1000);

        Assert.Null(await _reminder.GetMessageAsync());
    }

    [Fact]
    public async Task SpäterLässtDieÜbrigenEinstellungenStehen()
    {
        await _store.SaveSettingsAsync(
            new ApplicationSettings { RemindOfNewVersions = false, MaxInputFileSizeMegabytes = 7 });
        _clock.SetAge(100);

        await _reminder.PostponeAsync();

        ApplicationSettings settings = await _store.LoadSettingsAsync();
        Assert.False(settings.RemindOfNewVersions);
        Assert.Equal(7, settings.MaxInputFileSizeMegabytes);
        Assert.Equal(Released.AddDays(100), settings.UpdateReminderPostponedOn);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-5000)]
    public async Task LiegtDieUhrVorDerVeröffentlichungGibtEsKeinenHinweis(int age)
    {
        _clock.SetAge(age);

        Assert.Null(await _reminder.GetMessageAsync());
    }

    [Fact]
    public async Task EinSpäterAusDerZukunftZähltNicht()
    {
        // Beim Klick stand die Uhr falsch und wurde danach richtig gestellt.
        _clock.SetAge(5000);
        await _reminder.PostponeAsync();

        _clock.SetAge(100);

        Assert.NotNull(await _reminder.GetMessageAsync());
    }

    [Fact]
    public async Task OhneVeröffentlichungsdatumGibtEsKeinenHinweis()
    {
        _clock.SetAge(1000);

        Assert.Null(await new UpdateReminder(_store, _clock, released: null).GetMessageAsync());
    }

    [Fact]
    public void NachsehenÖffnetDieselbeAdresseWieDasÜberFensterUndNurAufKnopfdruck()
    {
        string viewModel = App("ViewModels", "UpdateReminderViewModel.cs");
        string window = App("Views", "MainWindow.xaml.cs");

        Assert.Matches(
            @"\[RelayCommand\]\s+private Task LookAsync\(\) => shellService\.OpenUriAsync\(ProjectLinks\.LatestRelease\);",
            viewModel);
        Assert.Equal(1, viewModel.Split("OpenUriAsync").Length - 1);
        Assert.DoesNotContain("LookCommand", window, StringComparison.Ordinal);
    }

    [Fact]
    public void DerHinweisStehtInEinerEigenenZeileUndLässtSichAbschalten()
    {
        string window = App("Views", "MainWindow.xaml");
        string settings = App("Views", "Dialogs", "SettingsWindow.xaml");
        string settingsViewModel = App("ViewModels", "SettingsViewModel.cs");
        string app = App("App.xaml.cs");

        Assert.Contains("x:Name=\"Versionshinweis\" Grid.Row=\"1\"", window, StringComparison.Ordinal);
        Assert.Equal(1, window.Split(" Grid.Row=\"1\"").Length - 1);
        Assert.Contains("Command=\"{Binding LookCommand}\"", window, StringComparison.Ordinal);
        Assert.Contains("Command=\"{Binding PostponeCommand}\"", window, StringComparison.Ordinal);
        Assert.Contains("IsChecked=\"{Binding RemindOfNewVersions}\"", settings, StringComparison.Ordinal);
        Assert.Contains(
            "settings with { RemindOfNewVersions = RemindOfNewVersions }",
            settingsViewModel, StringComparison.Ordinal);
        Assert.Contains("ProgramVersion.ReleaseDate", app, StringComparison.Ordinal);
    }

    private static string App(params string[] path)
        => File.ReadAllText(Path.Combine([TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", .. path]));

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset Now { get; private set; }

        public void SetAge(int days)
            => Now = new DateTimeOffset(Released.AddDays(days).ToDateTime(new TimeOnly(9, 0)), TimeSpan.FromHours(1));
    }
}
