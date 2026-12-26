using EInvoiceSender.Core.Diagnostics;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-060-TAB-01 – Spalten einer unbekannten Tabelle zuordnen und den Aufbau
/// beim nächsten Mal wieder erkennen.
///
/// Ausgangspunkt ist eine Rechnung über 260,00 netto, deren Mengenspalte
/// „Kolli“ heißt. Dieses Wort kennt die eingebaute Erkennung nicht.
/// </summary>
public sealed class TableAssignmentTests : LayoutDetection
{
    private const string Kolli = "Kolli";

    private static readonly double[] Lefts = [30, 80, 230, 300, 380, 470];

    private static readonly string[] Header = ["Pos.", "Bezeichnung", Kolli, "Einzelpreis", "Gesamtpreis", "MwSt"];
    private static readonly string[] First = ["1", "Beratung", "2", "100,00", "200,00", "19 %"];
    private static readonly string[] Second = ["2", "Unterlagen", "3", "20,00", "60,00", "19 %"];

    private static readonly string[][] Totals =
        [Sum("Gesamt Netto", "260,00"), Sum("Umsatzsteuer 19 %", "49,40"), Sum("Gesamtbetrag", "309,40")];

    private static readonly string[][] Invoice = [Header, First, Second, .. Totals];

    // ------------------------------------------------------------- Zuordnen

    [Fact]
    public async Task UnbekannterKopfWirdMitZuordnungVollständigGelesen()
    {
        TableAssignment assignment = await Assignment(Invoice);
        IReadOnlyList<AssignedHeading> headings = Headings(assignment);

        Assert.Equal(
            [ColumnRole.Position, ColumnRole.Description, null, ColumnRole.UnitPrice, ColumnRole.LineTotal, ColumnRole.Vat],
            headings.Select(heading => heading.Role));

        TableReading reading = assignment.Read(With(headings, Kolli, ColumnRole.Quantity));

        Assert.True(reading.IsAccepted, reading.Message);
        Assert.Equal(["Beratung", "Unterlagen"], reading.Positions.Select(position => position.Name));
        Assert.Equal(["2", "3"], reading.Positions.Select(position => position.Quantity));
        Assert.Contains("260,00", reading.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OhneZuordnungBleibtAllesWieVorher()
    {
        InvoiceDetectionResult result = await Detect(Pdf(Invoice));

        Assert.Equal(PositionRejection.NoHeader, result.PositionRejection);
        Assert.True(result.CanAssignColumns);
        Assert.Empty(result.Lines);
    }

    /// <summary>Kennt die eingebaute Erkennung den Kopf, gibt es nichts zuzuordnen.</summary>
    [Fact]
    public async Task BekannterKopfBietetKeineZuordnungAn()
    {
        InvoiceDetectionResult result = await Detect(Pdf([Known(), First, Second, .. Totals]));

        Assert.Equal(2, result.Lines.Count);
        Assert.False(result.CanAssignColumns);
        Assert.Null(TableAssignment.For(result));
    }

    /// <summary>
    /// Auch wenn die Tabelle aus einem anderen Grund fällt, ist der Kopf
    /// bekannt. Eine Zuordnung würde daran nichts ändern.
    /// </summary>
    [Fact]
    public async Task FalscheSummeBietetKeineZuordnungAn()
    {
        InvoiceDetectionResult result = await Detect(Pdf([Known(), First, Totals[0], Totals[1], Totals[2]]));

        Assert.Equal(PositionRejection.TotalsMismatch, result.PositionRejection);
        Assert.False(result.CanAssignColumns);
    }

    [Fact]
    public async Task ZeileMitDenMeistenBekanntenÜberschriftenWirdVorgeschlagen()
        => Assert.StartsWith("Pos. Bezeichnung", (await Assignment(Invoice)).SuggestRow()?.Text, StringComparison.Ordinal);

    [Fact]
    public async Task OhneBekannteÜberschriftenWirdKeineZeileVorgeschlagen()
        => Assert.Null((await Assignment([["A", "B", "C", "D", "E", "F"], First, Second, .. Totals])).SuggestRow());

    [Fact]
    public async Task ZeileMitBetragIstKeineÜberschrift()
    {
        TableAssignment assignment = await Assignment(Invoice);
        TableTextRow row = assignment.Rows.Single(row => row.Text.Contains("Beratung", StringComparison.Ordinal));

        Assert.False(row.CanBeHeading);
        Assert.Empty(assignment.SelectRows(row.Number, 1).Headings);
        Assert.Contains("Betrag", assignment.SelectRows(row.Number - 1, 2).Problem, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuswahlÜberDasEndeHinausWirdAbgelehnt()
    {
        TableAssignment assignment = await Assignment(Invoice);

        Assert.NotEmpty(assignment.SelectRows(assignment.Rows.Count - 1, 2).Problem);
        Assert.NotEmpty(assignment.SelectRows(-1, 1).Problem);
        Assert.NotEmpty(assignment.SelectRows(0, 4).Problem);
    }

    // ------------------------------------------------- Trennen und verbinden

    /// <summary>Zwei Überschriften, die im Kopf zu eng stehen, aber zwei Spalten benennen.</summary>
    [Fact]
    public async Task EngStehendeÜberschriftenLassenSichTrennen()
    {
        PositionedPdfText[] page =
        [
            At("Pos.", 30, 120), At("Bezeichnung", 80, 120), At("Kolli", 230, 120), At("Preis/Kolli", 252, 120),
            At("Gesamtpreis", 380, 120), At("MwSt", 470, 120),
            .. new[] { First, Second }.SelectMany((row, index) => new[]
            {
                At(row[0], 30, 138 + (index * 18)), At(row[1], 80, 138 + (index * 18)),
                At(row[2], 235, 138 + (index * 18)), At(row[3], 280, 138 + (index * 18)),
                At(row[4], 380, 138 + (index * 18)), At(row[5], 470, 138 + (index * 18)),
            }),
            .. Rows(Totals, 174),
        ];
        TableAssignment assignment = Assign(await Detect(TextPdfBuilder.CreatePositionedPages([page])));
        IReadOnlyList<AssignedHeading> headings = Headings(assignment);

        Assert.Equal("Kolli Preis/Kolli", headings[2].Text);
        Assert.True(headings[2].CanSplit);

        headings = TableAssignment.Split(headings, 2);

        Assert.Equal(["Kolli", "Preis/Kolli"], headings.Skip(2).Take(2).Select(heading => heading.Text));

        TableReading reading = assignment.Read(
            With(With(headings, "Kolli", ColumnRole.Quantity), "Preis/Kolli", ColumnRole.UnitPrice));

        Assert.True(reading.IsAccepted, reading.Message);
    }

    [Fact]
    public async Task GetrennteÜberschriftLässtSichWiederVerbinden()
    {
        TableAssignment assignment = await Assignment(
            [["Pos.", "Bezeichnung", "Kolli", "Preis je Kolli", "Gesamtpreis", "MwSt"], First, Second, .. Totals]);
        IReadOnlyList<AssignedHeading> headings = Headings(assignment);
        IReadOnlyList<AssignedHeading> split = TableAssignment.Split(headings, 3);

        Assert.Equal(headings.Count + 1, split.Count);
        Assert.Equal(
            headings.Select(heading => heading.Text),
            TableAssignment.JoinWithNext(split, 3).Select(heading => heading.Text));
        Assert.Same(headings, TableAssignment.JoinWithNext(headings, headings.Count - 1));
        Assert.Same(headings, TableAssignment.Split(headings, 0));
    }

    /// <summary>Beim Trennen darf keine Rolle doppelt vorausgewählt sein.</summary>
    [Fact]
    public async Task SchonVergebeneRolleBleibtBeimTrennenOffen()
    {
        TableAssignment assignment = await Assignment(
            [["Pos.", "Bezeichnung", "Kolli", "Preis je Kolli", "Gesamtpreis", "MwSt"], First, Second, .. Totals]);
        IReadOnlyList<AssignedHeading> headings = With(Headings(assignment), "Kolli", ColumnRole.UnitPrice);

        AssignedHeading price = TableAssignment.Split(headings, 3)[3];

        Assert.Equal("Preis", price.Text);
        Assert.Null(price.Role);
    }

    // ----------------------------------------------------------- Pflichtrollen

    [Fact]
    public async Task OffeneÜberschriftWirdBeimNamenGenannt()
    {
        TableAssignment assignment = await Assignment(Invoice);
        TableReading reading = assignment.Read(Headings(assignment));

        Assert.False(reading.IsAccepted);
        Assert.Contains("„Kolli“", reading.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ColumnRole.Ignored, "Es fehlt noch: Menge")]
    [InlineData(ColumnRole.UnitPrice, "„Einzelpreis“ ist mehrfach zugeordnet")]
    public async Task PflichtrollenGenauEinmal(ColumnRole role, string expected)
    {
        TableAssignment assignment = await Assignment(Invoice);
        TableReading reading = assignment.Read(With(Headings(assignment), Kolli, role));

        Assert.False(reading.IsAccepted);
        Assert.Contains(expected, reading.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Alle Wörter sind bekannt, nur die Reihenfolge nicht. Die Regel gilt
    /// beim zugeordneten Kopf unverändert.
    /// </summary>
    [Fact]
    public async Task GesamtpreisVorDemEinzelpreisBleibtAbgelehnt()
    {
        TableAssignment assignment = await Assignment(
        [
            ["Pos.", "Bezeichnung", "Menge", "Gesamtpreis", "Einzelpreis", "MwSt"],
            ["1", "Beratung", "2", "200,00", "100,00", "19 %"],
            ["2", "Unterlagen", "3", "60,00", "20,00", "19 %"],
            .. Totals,
        ]);
        TableReading reading = assignment.Read(Headings(assignment));

        Assert.False(reading.IsAccepted);
        Assert.Contains("Reihenfolge", reading.Message, StringComparison.Ordinal);
    }

    // ---------------------------------------------------- Falsche Zuordnungen

    /// <summary>
    /// Menge mal Preis ergibt vertauscht dasselbe. Dagegen hilft nur der
    /// Vergleich mit der PDF, und darauf weist die Vorschau hin.
    /// </summary>
    [Fact]
    public async Task VertauschteMengeUndPreisWerdenAngesprochen()
    {
        TableAssignment assignment = await Assignment(
        [
            ["Pos.", "Bezeichnung", "Satz", "Kolli", "Gesamtpreis", "MwSt"],
            ["1", "Beratung", "100,00", "2,00", "200,00", "19 %"],
            ["2", "Unterlagen", "20,00", "3,00", "60,00", "19 %"],
            .. Totals,
        ]);
        TableReading reading = assignment.Read(
            With(With(Headings(assignment), "Satz", ColumnRole.Quantity), Kolli, ColumnRole.UnitPrice));

        Assert.True(reading.IsAccepted, reading.Message);
        Assert.Contains(reading.Hints, hint => hint.Contains("vertauscht", StringComparison.Ordinal));
        Assert.Equal("100", reading.Positions[0].Quantity);
        Assert.Equal("2,00", reading.Positions[0].UnitPrice);
    }

    /// <summary>Eine Menge ohne Nachkommastellen fällt als Preis dagegen sofort auf.</summary>
    [Fact]
    public async Task GanzeMengeAlsEinzelpreisWirdAbgelehnt()
    {
        TableAssignment assignment = await Assignment(
            [["Pos.", "Bezeichnung", Kolli, "Satz", "Gesamtpreis", "MwSt"], First, Second, .. Totals]);
        TableReading reading = assignment.Read(
            With(With(Headings(assignment), Kolli, ColumnRole.UnitPrice), "Satz", ColumnRole.Quantity));

        AssertRefused(reading);
    }

    [Fact]
    public async Task NettoUndBruttoVertauschtGehtNichtAuf()
    {
        TableAssignment assignment = await Assignment(
        [
            ["Pos.", "Bezeichnung", Kolli, "Einzelpreis", "Wert", "Endwert"],
            ["1", "Beratung", "2", "100,00", "200,00", "238,00"],
            ["2", "Unterlagen", "3", "20,00", "60,00", "71,40"],
            .. Totals,
        ]);
        IReadOnlyList<AssignedHeading> headings = With(Headings(assignment), Kolli, ColumnRole.Quantity);

        Assert.True(assignment.Read(
            With(With(headings, "Wert", ColumnRole.LineTotal), "Endwert", ColumnRole.LineGrossTotal)).IsAccepted);
        AssertRefused(assignment.Read(
            With(With(headings, "Wert", ColumnRole.LineGrossTotal), "Endwert", ColumnRole.LineTotal)));
    }

    /// <summary>
    /// 10,00 Zuschlag je Zeile stecken in der Rechnungssumme. Wer die Spalte
    /// übergeht, bekommt keine Positionen, aber den passenden Hinweis.
    /// </summary>
    [Fact]
    public async Task ÜbergangeneZuschlagspalteGehtNichtAufUndWirdGenannt()
    {
        TableAssignment assignment = await Assignment(
        [
            ["Pos.", "Bezeichnung", Kolli, "Einzelpreis", "Zuschlag", "MwSt"],
            ["1", "Beratung", "2", "100,00", "10,00", "19 %"],
            ["2", "Unterlagen", "3", "20,00", "10,00", "19 %"],
            Sum("Gesamt Netto", "280,00"), Sum("Umsatzsteuer 19 %", "53,20"), Sum("Gesamtbetrag", "333,20"),
        ]);
        TableReading reading = assignment.Read(
            With(With(Headings(assignment), Kolli, ColumnRole.Quantity), "Zuschlag", ColumnRole.Ignored));

        AssertRefused(reading);
        Assert.Contains(reading.Hints, hint => hint.Contains("„Zuschlag“", StringComparison.Ordinal));
    }

    /// <summary>Geht es trotzdem auf, steht der Hinweis neben der Vorschau.</summary>
    [Fact]
    public async Task BetragUnterNichtVerwendenWirdAuchBeiErfolgGenannt()
    {
        TableAssignment assignment = await Assignment(Invoice);
        TableReading reading = assignment.Read(
            With(With(Headings(assignment), Kolli, ColumnRole.Quantity), "Gesamtpreis", ColumnRole.Ignored));

        Assert.True(reading.IsAccepted, reading.Message);
        Assert.Contains(reading.Hints, hint => hint.Contains("„Gesamtpreis“", StringComparison.Ordinal));
        Assert.DoesNotContain(reading.Hints, hint => hint.Contains("„MwSt“", StringComparison.Ordinal));
    }

    [Fact]
    public async Task MehrereSpaltenDürfenUnbenutztBleiben()
    {
        TableAssignment assignment = await Assignment(
        [
            ["Pos.", "Bezeichnung", Kolli, "Einzelpreis", "Lager", "Regal"],
            ["1", "Beratung", "2", "100,00", "Nord", "A7"],
            ["2", "Unterlagen", "3", "20,00", "Süd", "B2"],
            .. Totals,
        ]);
        TableReading reading = assignment.Read(With(With(With(
            Headings(assignment), Kolli, ColumnRole.Quantity), "Lager", ColumnRole.Ignored), "Regal", ColumnRole.Ignored));

        Assert.True(reading.IsAccepted, reading.Message);
        Assert.Single(reading.Hints);
        Assert.Equal(["Beratung", "Unterlagen"], reading.Positions.Select(position => position.Name));
    }

    [Fact]
    public async Task FalscheZeileWirdMitTextGezeigt()
    {
        TableAssignment assignment = await Assignment(
            [Header, First, ["2", "Unterlagen", "3", "20,00", "61,00", "19 %"], .. Totals]);
        TableReading reading = assignment.Read(With(Headings(assignment), Kolli, ColumnRole.Quantity));

        AssertRefused(reading);
        Assert.Contains("61,00", reading.Message, StringComparison.Ordinal);
    }

    /// <summary>„Stunden“ nennt die Einheit schon. Eine andere Einheit daneben ist ein Widerspruch.</summary>
    [Fact]
    public async Task StundenMitAndererEinheitWirdAbgelehnt()
    {
        string[] header = ["Pos.", "Bezeichnung", "Stunden", "VPE", "Satz", "MwSt"];
        string[] first = ["1", "Beratung", "2", "Std", "100,00", "19 %"];
        TableAssignment fitting = await Assignment(
            [header, first, ["2", "Unterlagen", "3", "Std", "20,00", "19 %"], .. Totals]);
        TableAssignment contradicting = await Assignment(
            [header, first, ["2", "Unterlagen", "3", "Stk", "20,00", "19 %"], .. Totals]);

        TableReading reading = fitting.Read(Units(fitting));

        Assert.True(reading.IsAccepted, reading.Message);
        AssertRefused(contradicting.Read(Units(contradicting)));

        static IReadOnlyList<AssignedHeading> Units(TableAssignment assignment)
            => With(With(Headings(assignment), "VPE", ColumnRole.Unit), "Satz", ColumnRole.UnitPrice);
    }

    // ---------------------------------------------- Mehrere Zeilen und Seiten

    [Fact]
    public async Task KopfÜberDreiZeilenWirdZusammengesetzt()
    {
        byte[] pdf = TextPdfBuilder.CreatePositionedPages(
        [
            [
                At("Rechnungsnummer: RE-2026-0601", 56, 32),
                At("Pos.", 30, 120), At("Bezeichnung", 80, 120), At("Kolli", 230, 120),
                At("Preis", 300, 120), At("Wert", 380, 120), At("MwSt", 470, 120),
                At("Anzahl", 230, 132), At("je", 300, 132), At("aller", 380, 132),
                At("Stück", 230, 144), At("Kolli", 300, 144), At("Kolli", 380, 144),
                .. Rows([First, Second, .. Totals], 162),
            ],
        ]);
        TableAssignment assignment = Assign(await Detect(pdf));
        TableTextRow row = assignment.Rows.Single(row => row.Text.StartsWith("Pos.", StringComparison.Ordinal));
        HeadingSelection selection = assignment.SelectRows(row.Number, 3);

        Assert.Equal(
            ["Pos.", "Bezeichnung", "Kolli Anzahl Stück", "Preis je Kolli", "Wert aller Kolli", "MwSt"],
            selection.Headings.Select(heading => heading.Text));

        TableReading reading = assignment.Read(With(With(With(
            selection.Headings, "Kolli Anzahl Stück", ColumnRole.Quantity),
            "Preis je Kolli", ColumnRole.UnitPrice), "Wert aller Kolli", ColumnRole.LineTotal));

        Assert.True(reading.IsAccepted, reading.Message);

        InvoiceDetectionResult next = await Detect(pdf, [reading.Layout!]);

        Assert.Equal(2, next.Lines.Count);
    }

    [Fact]
    public async Task WiederholterKopfAufDerFolgeseiteGehörtDazu()
    {
        byte[] pdf = TextPdfBuilder.CreatePositionedPages([Page([Header, First]), Page([Header, Second, .. Totals])]);
        TableAssignment assignment = Assign(await Detect(pdf));
        TableReading reading = assignment.Read(With(Headings(assignment), Kolli, ColumnRole.Quantity));

        Assert.True(reading.IsAccepted, reading.Message);
        Assert.Equal(2, (await Detect(pdf, [reading.Layout!])).Lines.Count);
    }

    [Fact]
    public async Task ZweiTabellenMitDenselbenÜberschriftenWerdenNichtZusammengefasst()
    {
        TableAssignment assignment = await Assignment([Header, First, Header, Second, .. Totals]);
        TableReading reading = assignment.Read(With(Headings(assignment), Kolli, ColumnRole.Quantity));

        AssertRefused(reading);
        Assert.Contains("mehrmals", reading.Message, StringComparison.Ordinal);
    }

    // ----------------------------------------------------- Gemerkter Aufbau

    [Fact]
    public async Task GemerkterAufbauLiestDieNächsteRechnungOhneZutun()
    {
        TableLayout layout = await Learn();
        InvoiceDetectionResult result = await Detect(
            Pdf(
            [
                Header, ["1", "Wartung", "4", "50,00", "200,00", "19 %"],
                Sum("Gesamt Netto", "200,00"), Sum("Umsatzsteuer 19 %", "38,00"), Sum("Gesamtbetrag", "238,00"),
            ]),
            [layout]);

        Assert.True(result.UsesRememberedLayout);
        Assert.Equal("Wartung", Assert.Single(result.Lines).Name);
        Assert.Contains(
            DetectionOverview.Describe(result),
            entry => entry.Text == "Positionen: mit Ihrem gemerkten Aufbau gelesen");
    }

    /// <summary>Die Lage der Spalten wird nicht gemerkt. Sie kommt aus der neuen PDF.</summary>
    [Fact]
    public async Task VerschobeneSpaltenStörenNicht()
    {
        TableLayout layout = await Learn();
        PositionedPdfText[] moved = [.. Page(Invoice).Select(text => text with { Left = text.Left + 22 })];

        Assert.Equal(2, (await Detect(TextPdfBuilder.CreatePositionedPages([moved]), [layout])).Lines.Count);
    }

    [Theory]
    [InlineData("Karton")]
    [InlineData("Kollo")]
    public async Task EineAndereÜberschriftGenügtUndDerAufbauGreiftNicht(string heading)
    {
        InvoiceDetectionResult result = await Detect(
            Pdf([[.. Header.Select(text => text == Kolli ? heading : text)], First, Second, .. Totals]),
            [await Learn()]);

        Assert.Equal(PositionRejection.NoHeader, result.PositionRejection);
        Assert.False(result.UsesRememberedLayout);
    }

    [Fact]
    public async Task ZusätzlicheÜberschriftVerhindertDenAufbau()
    {
        TableLayout layout = await Learn();

        InvoiceDetectionResult result = await Detect(
            Pdf(Invoice), [layout with { Headings = [.. layout.Headings.SkipLast(1)] }]);

        Assert.Equal(PositionRejection.NoHeader, result.PositionRejection);
        Assert.False(result.UsesRememberedLayout);
    }

    [Fact]
    public async Task GroßschreibungUndPunkteZählenNicht()
    {
        TableLayout layout = await Learn();
        InvoiceDetectionResult result = await Detect(
            Pdf([["POS", "Bezeichnung:", "KOLLI", "Einzelpreis", "Gesamtpreis", "MwSt."], First, Second, .. Totals]),
            [layout]);

        Assert.Equal(2, result.Lines.Count);
    }

    /// <summary>Auch der gemerkte Aufbau kann keine Prüfung abschalten.</summary>
    [Fact]
    public async Task GemerkterAufbauÜbernimmtNichtsBeiFalscherSumme()
    {
        InvoiceDetectionResult result = await Detect(
            Pdf(
            [
                Header, First, Second,
                Sum("Gesamt Netto", "270,00"), Sum("Umsatzsteuer 19 %", "51,30"), Sum("Gesamtbetrag", "321,30"),
            ]),
            [await Learn()]);

        Assert.Equal(PositionRejection.TotalsMismatch, result.PositionRejection);
        Assert.Empty(result.Lines);
        Assert.True(result.CanAssignColumns);
    }

    [Fact]
    public async Task EingebauteErkennungHatVorrang()
    {
        TableLayout layout = await Learn();
        TableLayout wrong = layout with
        {
            Headings = [.. Known().Select((text, index) => layout.Headings[index] with { Text = text })],
        };
        InvoiceDetectionResult result = await Detect(Pdf([Known(), First, Second, .. Totals]), [wrong]);

        Assert.Equal(2, result.Lines.Count);
        Assert.False(result.UsesRememberedLayout);
    }

    [Fact]
    public async Task ZweiPassendeAufbautenHebenSichAuf()
    {
        TableLayout layout = await Learn();
        InvoiceDetectionResult result = await Detect(Pdf(Invoice), [layout, layout with { SavedOn = new(2026, 1, 1) }]);

        Assert.Equal(PositionRejection.SeveralLayouts, result.PositionRejection);
        Assert.Empty(result.Lines);
        Assert.True(result.CanAssignColumns);
        Assert.False(result.UsesRememberedLayout);
    }

    // ------------------------------------------------------------- Übernehmen

    [Fact]
    public async Task ÜbernehmenErsetztNurDiePositionen()
    {
        InvoiceDetectionResult detection = await Detect(Pdf(Invoice));
        InvoiceDraft draft = Prefilled(detection);
        draft.InvoiceNumber = "VON-HAND";
        draft.BuyerName = "Kunde von Hand";
        draft.AddLine().Name = "Alte Position";

        TableAssignment assignment = Assign(detection);
        PrefillSummary summary = DraftPrefiller.ReplaceLines(
            draft, assignment.Read(With(Headings(assignment), Kolli, ColumnRole.Quantity)));

        Assert.Equal(2, summary.FilledLines);
        Assert.Equal(["Beratung", "Unterlagen"], draft.Lines.Select(line => line.Name));
        Assert.Equal("VON-HAND", draft.InvoiceNumber);
        Assert.Equal("Kunde von Hand", draft.BuyerName);
        Assert.Equal(260.00m, Calculate(draft)?.TaxBasisTotal);
    }

    [Fact]
    public async Task AbgelehnteTabelleÄndertDenEntwurfNicht()
    {
        InvoiceDetectionResult detection = await Detect(Pdf(Invoice));
        InvoiceDraft draft = Prefilled(detection);
        draft.AddLine().Name = "Alte Position";
        TableAssignment assignment = Assign(detection);

        PrefillSummary summary = DraftPrefiller.ReplaceLines(draft, assignment.Read(Headings(assignment)));

        Assert.Equal(0, summary.FilledLines);
        Assert.Equal("Alte Position", Assert.Single(draft.Lines).Name);
    }

    /// <summary>Der Rabatt gehört zur Rechenprobe. Ohne ihn stimmte die Summe im Formular nicht.</summary>
    [Fact]
    public async Task RabattAufDieGanzeRechnungKommtMit()
    {
        InvoiceDetectionResult detection = await Detect(Pdf(
        [
            Header, First, Second,
            Sum("Zwischensumme", "260,00"), Sum("10 % Rabatt", "26,00"),
            Sum("Nettobetrag", "234,00"), Sum("Umsatzsteuer 19 %", "44,46"), Sum("Gesamtbetrag", "278,46"),
        ]));
        InvoiceDraft draft = Prefilled(detection);
        TableAssignment assignment = Assign(detection);
        TableReading reading = assignment.Read(With(Headings(assignment), Kolli, ColumnRole.Quantity));

        Assert.True(reading.IsAccepted, reading.Message);
        Assert.Contains(reading.Hints, hint => hint.Contains("26,00", StringComparison.Ordinal));

        DraftPrefiller.ReplaceLines(draft, reading);

        Assert.Equal(234.00m, Calculate(draft)?.TaxBasisTotal);
    }

    /// <summary>
    /// Auch der Befreiungsgrund ist ein anderes Feld. Beim Austausch der
    /// Positionen darf er weder verschwinden noch überschrieben werden.
    /// </summary>
    [Fact]
    public async Task EigenerBefreiungsgrundBleibtBeimErsetzen()
    {
        InvoiceDetectionResult detection = await Detect(Pdf(
        [
            Header[..^1], First[..^1], Second[..^1], Sum("Gesamtbetrag", "260,00"),
            ["", "Gemäß § 19 UStG wird keine Umsatzsteuer berechnet."],
        ]));
        InvoiceDraft draft = Prefilled(detection);
        TableAssignment assignment = Assign(detection);
        TableReading reading = assignment.Read(With(Headings(assignment), Kolli, ColumnRole.Quantity));

        Assert.True(reading.IsAccepted, reading.Message);

        DraftPrefiller.ReplaceLines(draft, reading);
        ExemptionReasonDraft reason = Assert.Single(draft.ExemptionReasons);
        Assert.Contains("§ 19 UStG", reason.Reason, StringComparison.Ordinal);

        reason.Reason = "Eigener Text";
        DraftPrefiller.ReplaceLines(draft, reading);

        Assert.Equal("Eigener Text", Assert.Single(draft.ExemptionReasons).Reason);
        Assert.Equal(2, draft.Lines.Count);
    }

    // ------------------------------------------------------ Satz in Schritt 2

    [Fact]
    public async Task DerSatzInSchrittZweiPasstZumStand()
    {
        TableLayout layout = await Learn();
        string[][] wrong = [Header, First, .. Totals];

        Assert.StartsWith("Die Tabelle wurde nicht erkannt.", await Text(Invoice), StringComparison.Ordinal);
        Assert.Contains("mit Ihrem gemerkten Aufbau gelesen", await Text(Invoice, layout), StringComparison.Ordinal);
        Assert.Contains("nicht auf", await Text(wrong, layout), StringComparison.Ordinal);
        Assert.StartsWith("Mehrere gemerkte Aufbauten", await Text(Invoice, layout, layout), StringComparison.Ordinal);
        Assert.Empty(await Text([Known(), First, Second, .. Totals], layout));

        async Task<string> Text(string[][] rows, params TableLayout[] layouts)
            => TableAssignment.Describe(await Detect(Pdf(rows), layouts));
    }

    // --------------------------------------------------------- Fehlermeldung

    [Fact]
    public async Task FehlermeldungNenntNurObEinAufbauBenutztWurde()
    {
        InvoiceDetectionResult result = await Detect(Pdf(Invoice), [await Learn()]);
        string report = ProblemReport.Create(new ProblemReportFacts { Detection = result });

        Assert.Contains("Positionen: erkannt, mit gemerktem Aufbau", report, StringComparison.Ordinal);
        Assert.DoesNotContain(Kolli, report, StringComparison.OrdinalIgnoreCase);

        foreach (string[] header in new[] { Known(), Header })
        {
            InvoiceDetectionResult plain = await Detect(Pdf([header, First, Second, .. Totals]));

            Assert.DoesNotContain(
                "gemerkt", ProblemReport.Create(new ProblemReportFacts { Detection = plain }), StringComparison.Ordinal);
        }
    }

    // --------------------------------------------------------- Hilfsmittel

    private static string[] Known() => [.. Header.Select(text => text == Kolli ? "Menge" : text)];

    private async Task<TableLayout> Learn()
    {
        TableAssignment assignment = await Assignment(Invoice);

        return assignment.Read(With(Headings(assignment), Kolli, ColumnRole.Quantity)).Layout!;
    }

    private async Task<TableAssignment> Assignment(string[][] rows) => Assign(await Detect(Pdf(rows)));

    private static TableAssignment Assign(InvoiceDetectionResult detection)
    {
        TableAssignment? assignment = TableAssignment.For(detection);
        Assert.NotNull(assignment);

        return assignment;
    }

    /// <summary>Die Überschriften der ersten Tabellenzeile, wie das Fenster sie zeigt.</summary>
    private static IReadOnlyList<AssignedHeading> Headings(TableAssignment assignment)
    {
        TableTextRow row = assignment.Rows.First(row => row.Text.StartsWith("Pos.", StringComparison.Ordinal));
        HeadingSelection selection = assignment.SelectRows(row.Number, 1);
        Assert.Empty(selection.Problem);

        return selection.Headings;
    }

    private static IReadOnlyList<AssignedHeading> With(
        IReadOnlyList<AssignedHeading> headings, string text, ColumnRole role)
    {
        Assert.Single(headings, heading => heading.Text == text);

        return [.. headings.Select(heading => heading.Text == text ? heading with { Role = role } : heading)];
    }

    private static void AssertRefused(TableReading reading)
    {
        Assert.False(reading.IsAccepted, reading.Message);
        Assert.NotEmpty(reading.Message);
        Assert.Empty(reading.Positions);
        Assert.Null(reading.Layout);
        Assert.Null(reading.Detection);
    }

    private static string[] Sum(string label, string amount) => ["", label, "", "", amount];

    private static byte[] Pdf(string[][] rows) => TextPdfBuilder.CreatePositionedPages([Page(rows)]);

    private static PositionedPdfText At(string text, double left, double top) => new(text, left, top);

    private static List<PositionedPdfText> Page(string[][] rows)
        => [At("Rechnungsnummer: RE-2026-0601", 56, 32), .. Rows(rows, 120)];

    private static IEnumerable<PositionedPdfText> Rows(string[][] rows, double top)
        => rows.SelectMany((row, index) => row
            .Select((text, column) => At(text, Lefts[column], top + (index * 18)))
            .Where(cell => cell.Text.Length > 0));
}
