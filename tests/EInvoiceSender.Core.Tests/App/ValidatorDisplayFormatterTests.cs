using EInvoiceSender.App.Presentation;
using EInvoiceSender.Core.Services;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Prüft, was in Schritt 5 unter „Verwendete Prüfwerkzeuge“ steht.
/// </summary>
public sealed class ValidatorDisplayFormatterTests
{
    /// <summary>
    /// Auf dem Rechner des Anwenders ist nie ein Referenzvalidator
    /// eingerichtet. Die Überschrift stand dort deshalb immer ohne Inhalt.
    /// </summary>
    [Fact]
    public void OhnePrüfwerkzeugStehtDasAusdrücklichDa()
    {
        string line = Assert.Single(ValidatorDisplayFormatter.Describe([]));

        Assert.Equal(
            "Es war kein externer Validator eingerichtet. "
            + "Die Datei wurde nur mit den eingebauten Prüfungen kontrolliert.",
            line);
    }

    [Fact]
    public void EinNichtAusgeführtesWerkzeugSiehtNieWieEinBestandenesAus()
    {
        IReadOnlyList<string> lines = ValidatorDisplayFormatter.Describe(
        [
            new ValidatorInfo("Mustang", "2.24.0", WasExecuted: true),
            new ValidatorInfo("veraPDF", null, WasExecuted: false, Note: "Java fehlt"),
        ]);

        Assert.Equal(["Mustang 2.24.0: ausgeführt", "veraPDF: NICHT AUSGEFÜHRT – Java fehlt"], lines);
    }
}
