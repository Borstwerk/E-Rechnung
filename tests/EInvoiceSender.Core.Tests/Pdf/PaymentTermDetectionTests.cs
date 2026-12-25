using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Settings;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-041-DET-03 – das Zahlungsziel aus einer Tageszahl.
///
/// Rechnungsdatum aller Seiten ist der 15.12.2026.
/// </summary>
public sealed class PaymentTermDetectionTests : LayoutDetection
{
    [Theory]
    [InlineData("Zahlbar innerhalb von 14 Tagen ohne Abzug.", 14)]
    [InlineData("Zahlbar innerhalb 14 Tagen", 14)]
    [InlineData("Zahlbar binnen 14 Tagen ab Rechnungsdatum.", 14)]
    [InlineData("Zahlbar in 14 Tagen", 14)]
    [InlineData("Zahlungsziel: 30 Tage", 30)]
    [InlineData("Zahlungsziel 30 Tage", 30)]
    [InlineData("Zahlungsbedingungen: 30 Tage netto", 30)]
    [InlineData("30 Tage netto", 30)]
    [InlineData("30 Tage netto Kasse", 30)]
    [InlineData("30 Tage rein netto", 30)]
    [InlineData("Bitte überweisen Sie den Betrag von 309,40 EUR innerhalb von 14 Tagen.", 14)]
    [InlineData("Bitte begleichen Sie die Rechnung innerhalb der nächsten 10 Tage.", 10)]
    [InlineData("14 Tage 3 % Skonto, 30 Tage netto", 30)]
    [InlineData("30 Tage netto, 14 Tage 3 % Skonto", 30)]
    [InlineData("10 Tage 3 %, 20 Tage 2 % Skonto, 40 Tage netto", 40)]
    [InlineData("Bei Zahlung innerhalb von 10 Tagen 2 % Skonto, innerhalb von 30 Tagen ohne Abzug.", 30)]
    [InlineData("14Tg/3%/30", 30)]
    [InlineData("Zahlung: 14 Tg./3 %/30 Tg.", 30)]
    [InlineData("Zahlungsbedingungen: 8 T / 2,5 % / 21 T", 21)]
    public async Task TageOhneAbzugErgebenDasFälligkeitsdatum(string text, int days)
    {
        InvoiceDraft draft = Prefilled(await Notes(text));

        Assert.Equal(new DateOnly(2026, 12, 15).AddDays(days), draft.DueDate);
        Assert.Equal(FieldOrigin.DetectedUncertain, draft.OriginOf(nameof(draft.DueDate)));
        Assert.Equal(text, draft.PaymentTerms);
        Assert.Equal(FieldOrigin.DetectedUncertain, draft.OriginOf(nameof(draft.PaymentTerms)));
    }

    [Theory]
    [InlineData("Zahlbar innerhalb von 14 Tagen nach Erhalt der Rechnung.")]
    [InlineData("Zahlbar 14 Tage nach Rechnungserhalt")]
    [InlineData("Zahlbar innerhalb von 14 Tagen nach Eingang der Ware.")]
    [InlineData("Zahlbar sofort ohne Abzug.")]
    [InlineData("Lieferung innerhalb von 14 Tagen, Zahlung per Überweisung")]
    [InlineData("Die Lieferzeit beträgt 14 Tage.")]
    [InlineData("Sie können den Vertrag innerhalb von 14 Tagen widerrufen.")]
    [InlineData("Widerruf innerhalb von 14 Tagen, Rückzahlung innerhalb von 14 Tagen")]
    [InlineData("Nach 30 Tagen geraten Sie in Zahlungsverzug.")]
    [InlineData("Beanstandungen bitte innerhalb von 14 Tagen.")]
    [InlineData("Bitte antworten Sie uns innerhalb von 14 Tagen.")]
    [InlineData("Zahlung per Überweisung. Bitte antworten Sie innerhalb von 14 Tagen.")]
    [InlineData("Zahlbar innerhalb von 10 Tagen abzüglich 2 % Skonto.")]
    [InlineData("Bei Zahlung innerhalb von 10 Tagen 2 % Skonto")]
    [InlineData("14 Tage 3 % Skonto, 30 Tage")]
    [InlineData("Zahlbar innerhalb von 10 Tagen mit Skonto")]
    [InlineData("Bei Zahlung innerhalb von 10 Tagen 5,00 EUR Nachlass")]
    [InlineData("Zahlbar innerhalb von 10 Tagen abzgl. 5,00 EUR")]
    [InlineData("30Tg/3%/14")]
    [InlineData("14Tg/3%")]
    [InlineData("Zahlbar innerhalb von 14 bis 30 Tagen")]
    [InlineData("Zahlbar innerhalb von 10 Werktagen")]
    [InlineData("Zahlungsziel: 30 Tage zum Monatsende")]
    [InlineData("Zahlbar innerhalb von 0 Tagen")]
    [InlineData("Miete für 30 Tage netto 500,00")]
    [InlineData("Zahlung per Überweisung. Das Angebot gilt 30 Tage.")]
    public async Task UnklareOderFremdeFristBleibtLeer(string text)
    {
        InvoiceDraft draft = Prefilled(await Notes(text));

        Assert.Null(draft.DueDate);
        Assert.Empty(draft.PaymentTerms);
    }

    /// <summary>
    /// Bricht der Satz hinter der Frist um, steht das Entscheidende erst in der
    /// nächsten Zeile. Eine Skontofrist würde sonst zur Fälligkeit.
    /// </summary>
    [Theory]
    [InlineData("Bei Zahlung innerhalb von 10 Tagen gewähren wir", "2 % Skonto auf den Rechnungsbetrag.")]
    [InlineData("Bei Zahlung innerhalb von 10 Tagen gewähren wir Ihnen", "Skonto in Höhe von 2 %.")]
    [InlineData("Bei Zahlung innerhalb von 10 Tagen", "2 % Skonto, sonst 30 Tage netto")]
    [InlineData("Bei Überweisung innerhalb von 10 Tagen dürfen Sie", "Skonto abziehen.")]
    [InlineData("Zahlbar innerhalb von 10 Tagen abzüglich", "2 % Skonto.")]
    [InlineData("Zahlbar innerhalb von 10 Tagen mit", "Skonto von 2 %.")]
    [InlineData("Zahlbar in 10 Tagen", "2 % Skonto")]
    [InlineData("Zahlbar innerhalb von 14 Tagen", "nach Erhalt der Rechnung.")]
    [InlineData("Zahlbar innerhalb von 14 Tagen nach", "Erhalt der Rechnung.")]
    [InlineData("30 Tage netto", "nach Rechnungserhalt")]
    [InlineData("Bitte überweisen Sie den Betrag innerhalb von 14", "Tagen nach", "Erhalt der Rechnung.")]
    [InlineData("Wir gewähren 2 % Skonto", "bei Zahlung innerhalb von 10 Tagen.")]
    [InlineData("Abzüglich 2 % Skonto", "zahlbar innerhalb von 10 Tagen.")]
    [InlineData("Bei Zahlung innerhalb von 10 Tagen mit Skonto", "30 Tage netto")]
    public async Task UmbruchHinterDerFristVerdecktKeineEinschränkung(params string[] lines)
    {
        InvoiceDraft draft = Prefilled(await Notes(lines));

        Assert.Null(draft.DueDate);
        Assert.Empty(draft.PaymentTerms);
    }

    /// <summary>Eine neue Angabe in der Zeile darunter schränkt die Frist nicht ein.</summary>
    [Theory]
    [InlineData("Zahlungsziel: 30 Tage", "Lieferung per Spedition")]
    [InlineData("Zahlbar innerhalb von 30 Tagen.", "nach Erhalt bitte prüfen")]
    [InlineData("Zahlbar innerhalb von 30 Tagen ohne Abzug,", "innerhalb von 10 Tagen 2 % Skonto")]
    [InlineData("30 Tage netto", "14 Tage 3 % Skonto")]
    [InlineData("14 Tage 3 % Skonto", "zahlbar innerhalb von 30 Tagen")]
    [InlineData("Alle Preise zzgl. 19 % USt", "zahlbar innerhalb von 30 Tagen")]
    [InlineData("Zahlbar innerhalb von 30 Tagen", "ab Rechnungsdatum.")]
    public async Task EigeneAngabeInDerNächstenZeileStörtNicht(params string[] lines)
        => Assert.Equal(new DateOnly(2027, 1, 14), Prefilled(await Notes(lines)).DueDate);

    [Fact]
    public async Task UmbruchImSatzWirdGelesen()
    {
        InvoiceDraft draft = Prefilled(await Notes(
            "Bitte überweisen Sie den Rechnungsbetrag innerhalb von 14", "Tagen auf das unten genannte Konto."));

        Assert.Equal(new DateOnly(2026, 12, 29), draft.DueDate);
    }

    [Fact]
    public async Task SkontoUndNettoAufZweiZeilen()
    {
        InvoiceDraft draft = Prefilled(await Notes(
            "Bei Zahlung innerhalb von 10 Tagen 2 % Skonto", "30 Tage netto Kasse"));

        Assert.Equal(new DateOnly(2027, 1, 14), draft.DueDate);
        Assert.Equal("Bei Zahlung innerhalb von 10 Tagen 2 % Skonto 30 Tage netto Kasse", draft.PaymentTerms);
    }

    [Fact]
    public async Task DieselbeFristZweimalIstKeinWiderspruch()
        => Assert.Equal(new DateOnly(2026, 12, 29), Prefilled(await Notes(
            "Zahlungsziel: 14 Tage", "Zahlbar innerhalb von 14 Tagen.")).DueDate);

    [Fact]
    public async Task ZweiVerschiedeneFristenBleibenLeer()
    {
        InvoiceDraft draft = Prefilled(await Notes("Zahlungsziel: 14 Tage", "Zahlbar innerhalb von 30 Tagen."));

        Assert.Null(draft.DueDate);
        Assert.Empty(draft.PaymentTerms);
    }

    /// <summary>Das Datum in der Zeile darunter gehört nicht zur Tageszahl.</summary>
    [Fact]
    public async Task DatumUnterDerTageszahlWirdNichtZurFälligkeit()
        => Assert.Equal(new DateOnly(2026, 12, 29), Prefilled(await Notes(
            "Zahlungsziel: 14 Tage", "Auftrag vom 01.10.2026")).DueDate);

    [Fact]
    public async Task GedrucktesDatumHatVorrangUndDerWiderspruchWirdGenannt()
    {
        InvoiceDetectionResult result = await Notes("Fällig am 31.12.2026", "Zahlbar innerhalb von 14 Tagen.");
        var draft = new InvoiceDraft();
        PrefillSummary summary = DraftPrefiller.Apply(draft, result);

        Assert.Equal(new DateOnly(2026, 12, 31), draft.DueDate);
        Assert.Contains("passt nicht zu", PrefillNotice.Describe(summary), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PassendesGedrucktesDatumBrauchtKeinenHinweis()
    {
        InvoiceDetectionResult result = await Notes("Fällig am 29.12.2026", "Zahlbar innerhalb von 14 Tagen.");
        string notice = PrefillNotice.Describe(DraftPrefiller.Apply(new InvoiceDraft(), result));

        Assert.DoesNotContain("passt nicht zu", notice, StringComparison.Ordinal);
        Assert.DoesNotContain("berechnet", notice, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DerHinweisNenntDieTextstelle()
    {
        string notice = PrefillNotice.Describe(
            DraftPrefiller.Apply(new InvoiceDraft(), await Notes("Zahlungsziel: 30 Tage")));

        Assert.Contains("Fälligkeitsdatum ist aus „Zahlungsziel: 30 Tage“ berechnet", notice, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Schritt1ZeigtDieTage()
        => Assert.Contains(
            DetectionOverview.Describe(await Notes("Zahlungsziel: 30 Tage")),
            entry => entry.Kind == DetectionEntryKind.Uncertain
                     && entry.Text.Contains("Zahlungsziel erkannt: 30 Tage", StringComparison.Ordinal));

    // ------------------------------------------ Zusammenspiel mit dem Formular

    private static readonly DetectedValue<DetectedPaymentTerm> ThirtyDays =
        new(new DetectedPaymentTerm(30, "30 Tage netto"), DetectionConfidence.Medium);

    private static readonly CompanyTemplate Template = new()
    {
        DefaultPaymentTerms = "Zahlbar innerhalb von 15 Tagen ohne Abzug.",
        DefaultPaymentTermDays = 15,
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DieFirmenvorlageTrittHinterDieRechnungZurück(bool templateFirst)
    {
        var draft = new InvoiceDraft();

        if (templateFirst)
        {
            CompanyTemplateApplier.Apply(draft, Template);
        }

        DraftPrefiller.Apply(draft, Detection(new DateOnly(2026, 8, 10)));

        if (!templateFirst)
        {
            CompanyTemplateApplier.Apply(draft, Template);
        }

        Assert.Equal(new DateOnly(2026, 9, 9), draft.DueDate);
        Assert.Equal("30 Tage netto", draft.PaymentTerms);
    }

    [Fact]
    public void EigeneEingabenBleiben()
    {
        var draft = new InvoiceDraft { DueDate = new DateOnly(2026, 8, 20), PaymentTerms = "wie besprochen" };

        DraftPrefiller.Apply(draft, Detection(new DateOnly(2026, 8, 10)));

        Assert.Equal(new DateOnly(2026, 8, 20), draft.DueDate);
        Assert.Equal("wie besprochen", draft.PaymentTerms);
    }

    /// <summary>Wer das Rechnungsdatum berichtigt, bekommt keine alte Fälligkeit.</summary>
    [Fact]
    public void DieFälligkeitFolgtDemBerichtigtenRechnungsdatum()
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, Detection(new DateOnly(2026, 8, 10)));

        draft.IssueDate = new DateOnly(2026, 8, 12);

        Assert.Equal(new DateOnly(2026, 9, 11), draft.DueDate);

        draft.DueDate = new DateOnly(2026, 9, 1);
        draft.IssueDate = new DateOnly(2026, 8, 14);

        Assert.Equal(new DateOnly(2026, 9, 1), draft.DueDate);
    }

    /// <summary>
    /// Ohne gelesenes Rechnungsdatum steht im Formular der heutige Tag. Daraus
    /// darf keine Fälligkeit entstehen, auch nicht über die Firmenvorlage.
    /// </summary>
    [Fact]
    public void OhneRechnungsdatumBleibtDieFälligkeitLeerBisEinesEingetragenIst()
    {
        var draft = new InvoiceDraft();
        CompanyTemplateApplier.Apply(draft, Template);
        PrefillSummary summary = DraftPrefiller.Apply(draft, Detection(null));

        Assert.Null(draft.DueDate);
        Assert.DoesNotContain("berechnet", PrefillNotice.Describe(summary), StringComparison.Ordinal);

        draft.IssueDate = new DateOnly(2026, 8, 10);

        Assert.Equal(new DateOnly(2026, 9, 9), draft.DueDate);
    }

    [Fact]
    public void NeueRechnungVergisstDieTage()
    {
        var draft = new InvoiceDraft();
        DraftPrefiller.Apply(draft, Detection(new DateOnly(2026, 8, 10)));

        draft.Reset();
        draft.IssueDate = new DateOnly(2026, 8, 12);

        Assert.Null(draft.DueDate);
    }

    private static InvoiceDetectionResult Detection(DateOnly? issueDate) => new()
    {
        HasUsableText = true,
        IssueDate = issueDate is { } date ? new DetectedValue<DateOnly>(date, DetectionConfidence.High) : null,
        PaymentTerm = ThirtyDays,
    };

    private Task<InvoiceDetectionResult> Notes(params string[] notes)
        => DetectTable(
            [
                TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
                TableColumn.Text("Menge", 220), TableColumn.Text("Einheit", 265),
                TableColumn.Money("Einzelpreis", 340, 395), TableColumn.Money("Gesamtpreis", 455, 510),
            ],
            [["1", "Beratung", "2", "Std.", "100,00", "200,00"], ["2", "Unterlagen", "3", "Stk.", "20,00", "60,00"]],
            [("Gesamt Netto", "260,00 EUR"), ("Umsatzsteuer 19 %", "49,40 EUR"), ("Gesamtbetrag", "309,40 EUR")],
            notes);
}
