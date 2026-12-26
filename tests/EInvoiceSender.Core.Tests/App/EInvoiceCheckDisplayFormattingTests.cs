using System.Globalization;
using EInvoiceSender.App.Presentation;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Prüft die rein darstellende Aufbereitung des Prüffensters. Die fachlichen
/// Werte und Regelkennungen bleiben dabei unverändert im Core bestehen.
/// </summary>
public sealed class EInvoiceCheckDisplayFormattingTests
{
    /// <summary>ER-070-FIX-04: Der Grund steht oben und nicht erst weit unten bei den Befunden.</summary>
    [Fact]
    public void EineUnlesbareDateiNenntIhrenGrundSofort()
    {
        ValidationReport report = new ValidationReportBuilder()
            .Information("A", "Nebensache.")
            .Error("B", "Das ist keine E-Rechnung.")
            .Error("C", "Noch etwas.")
            .Build();

        Assert.Equal(
            "Das ist keine E-Rechnung. Die Datei wurde nicht verändert.",
            EInvoiceCheckDisplayFormatter.FormatUnreadable(report));
        Assert.Equal(
            "Die Datei ließ sich nicht vollständig lesen. Die Datei wurde nicht verändert.",
            EInvoiceCheckDisplayFormatter.FormatUnreadable(ValidationReport.Empty));
    }

    [Fact]
    public void RechnungsdatumIstAuchUnterEnUsEinDeutschesDatumOhneUhrzeit()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            string text = EInvoiceCheckDisplayFormatter.FormatDate(new DateOnly(2026, 8, 10));

            Assert.Equal("10.08.2026", text);
            Assert.DoesNotContain(":", text, StringComparison.Ordinal);
            Assert.DoesNotContain("AM", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("PM", text, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void GeldbetragVerwendetDeutschesZahlenformatUndRechnungswährung()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            Assert.Equal("600,00 EUR", EInvoiceCheckDisplayFormatter.FormatMoney(600m, "EUR"));
            Assert.Equal("714,50 USD", EInvoiceCheckDisplayFormatter.FormatMoney(714.5m, "USD"));
            Assert.DoesNotContain(
                "EUR",
                EInvoiceCheckDisplayFormatter.FormatMoney(714.5m, "USD"),
                StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("380", "380 – Handelsrechnung")]
    [InlineData("381", "381 – Gutschrift")]
    [InlineData("384", "384 – Rechnungskorrektur")]
    [InlineData("999", "999")]
    [InlineData("abc", "abc")]
    [InlineData(null, "–")]
    public void DieRechnungsartStehtMitKlartextDa(string? code, string expected)
        => Assert.Equal(expected, EInvoiceCheckDisplayFormatter.FormatTypeCode(code));

    [Fact]
    public void DieUrsprünglicheRechnungStehtMitDatumDa()
    {
        var date = new DateOnly(2026, 12, 1);

        Assert.Equal("RE-1 vom 01.12.2026", EInvoiceCheckDisplayFormatter.FormatPrecedingInvoice(["RE-1"], date));
        Assert.Equal("RE-1", EInvoiceCheckDisplayFormatter.FormatPrecedingInvoice(["RE-1"], null));
        Assert.Equal("RE-1, RE-2", EInvoiceCheckDisplayFormatter.FormatPrecedingInvoice(["RE-1", "RE-2"], date));
        Assert.Equal("–", EInvoiceCheckDisplayFormatter.FormatPrecedingInvoice([], null));
        Assert.Equal("–", EInvoiceCheckDisplayFormatter.FormatPrecedingInvoice(null, null));
    }

    [Fact]
    public void NormregelBleibtMitVerständlicherTechnischerBeschriftungSichtbar()
    {
        ValidationFinding finding = ValidationFinding.Error(
            "APP-SEL-004",
            "Für die elektronische Rechnung fehlt eine eindeutige Verkäuferkennung.",
            "Seller.VatId",
            normRule: "BR-CO-26");

        string text = EInvoiceCheckDisplayFormatter.FormatTechnicalDetails(finding);

        Assert.Equal(
            "Technische Details: EN 16931 – Verkäuferidentifikation (BR-CO-26) "
            + "· interne Kennung APP-SEL-004",
            text);
        Assert.DoesNotContain(finding.Message, text, StringComparison.Ordinal);
    }

    [Fact]
    public void InterneKennungErfindetKeineNormregel()
    {
        ValidationFinding finding = ValidationFinding.Warning(
            "APP-CHK-099",
            "Die technische Bestandsaufnahme ist unvollständig.");

        string text = EInvoiceCheckDisplayFormatter.FormatTechnicalDetails(finding);

        Assert.Equal("Technische Details: Interne Kennung APP-CHK-099", text);
        Assert.DoesNotContain("EN 16931", text, StringComparison.Ordinal);
        Assert.DoesNotContain("BR-", text, StringComparison.Ordinal);
    }
}
