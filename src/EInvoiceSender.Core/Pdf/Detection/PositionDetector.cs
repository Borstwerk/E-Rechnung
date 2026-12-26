using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Eine vollständig erkannte Rechnungsposition. Der explizite Gesamtpreis
/// bleibt reine Evidenz und wird nicht zu einem zweiten Rechnungsfeld.
/// </summary>
/// <param name="UnitCode">
/// Die Mengeneinheit – oder <see langword="null"/>, wenn die Rechnung gar
/// keine nennt.
///
/// **Diese drei Fälle dürfen nie zusammenfallen:** eine vorhandene und
/// verstandene Einheit ergibt einen Code; eine im Dokument nicht vorhandene
/// Einheit ergibt <see langword="null"/>; eine vorhandene, aber nicht
/// unterstützte Einheit verwirft die gesamte Tabelle und erreicht diesen Typ
/// nie. Ein Platzhalter wie <c>"XXX"</c> oder ein stiller <c>"C62"</c> würde
/// den zweiten und den dritten Fall verwechseln – und zwar in der Richtung,
/// die eine falsche Rechnung erzeugt.
/// </param>
/// <param name="AllowanceAmount">
/// Der Rabatt der Position in Euro, auch wenn die PDF ihn in Prozent nennt.
/// </param>
internal sealed record DetectedInvoiceLine(
    int Number,
    string Name,
    string? Description,
    decimal Quantity,
    string? UnitCode,
    decimal NetUnitPrice,
    decimal? ExplicitLineTotal,
    VatCategory VatCategory,
    decimal VatRate,
    IReadOnlyList<string> Evidence,
    decimal AllowanceAmount = 0m);

/// <summary>Das isolierte Phase-A-Ergebnis einer vollständigen Tabelle.</summary>
internal sealed record PositionDetectionResult
{
    public static PositionDetectionResult Empty { get; } = new();

    public static PositionDetectionResult Rejected(PositionRejection reason) => new() { Rejection = reason };

    /// <summary>Warum es keine Positionen gibt. Leer, wenn welche da sind.</summary>
    public PositionRejection Rejection { get; init; }

    public IReadOnlyList<DetectedInvoiceLine> Lines { get; init; } = [];
    public int? PageNumber { get; init; }
    public string? HeaderText { get; init; }

    public bool HasPositions => Lines.Count > 0;

    /// <summary>Rabatt und Zuschläge auf die ganze Rechnung, die in der Rechenprobe aufgehen.</summary>
    public IReadOnlyList<DetectedAllowanceCharge> AllowancesAndCharges { get; init; } = [];

    /// <summary>
    /// Die Summen unterhalb von Rabatt und Zuschlägen, falls es solche gibt.
    /// Sie stammen allein aus der PDF; aus Positionen wird nichts korrigiert.
    /// </summary>
    public DetectedTotals? Totals { get; init; }
}

/// <summary>
/// Erkennt ausschließlich eine eng begrenzte Positionstabelle. Sie darf sich
/// über mehrere Seiten ziehen, wenn jede ihren Kopf wiederholt
/// (<see cref="PositionTablePages"/>). Weitere Dokumentseiten dürfen
/// Begleittext, aber keinen zweiten Tabellenkörper tragen.
/// </summary>
internal static class PositionDetector
{
    private const decimal DocumentTotalTolerance = 0.02m;

    private static readonly string[] EndMarkers =
    [
        "gesamt netto",
        "summe netto",
        "nettosumme",
        "nettobetrag",
        "zwischensumme",
        "umsatzsteuer",
        "mehrwertsteuer",
        "gesamt brutto",
        "gesamtbetrag",
        "rechnungsbetrag",
        "gesamtsumme",
        "zahlbetrag",
        "zu zahlen",
        "bruttobetrag",
        "endsumme",
    ];

    /// <param name="lines">Alle Textzeilen des Dokuments.</param>
    /// <param name="totals">Die unabhängig erkannten Dokumentsummen.</param>
    /// <param name="smallBusiness">
    /// Beruft sich das Dokument auf § 19 UStG
    /// (<see cref="SmallBusinessNoteDetector"/>)? Dann sind alle Positionen
    /// steuerbefreit und tragen den Satz null.
    /// </param>
    /// <param name="signed">
    /// Dürfen Mengen und Beträge ein Minus tragen? Nur bei Storno, Korrektur
    /// und Gutschrift.
    /// </param>
    public static PositionDetectionResult Detect(
        IReadOnlyList<PdfTextLine> lines,
        DetectedTotals totals,
        bool smallBusiness = false,
        bool signed = false)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(totals);

        if (lines.Count == 0)
        {
            return PositionDetectionResult.Empty;
        }

        lines = PositionTableHeader.JoinTwoLineHeaders(lines);

        HeaderLayout[] headers =
        [
            .. lines.Select(PositionTableHeader.TryBuildHeader)
                .Where(header => header is not null)
                .Cast<HeaderLayout>()
                .Select(header => header with { IsSigned = signed }),
        ];

        PdfTextLine[] headerLines = [.. headers.Select(candidate => candidate.Line)];

        if (!PositionTablePages.FormOneTable(headerLines))
        {
            return PositionDetectionResult.Rejected(
                headers.Length == 0 ? PositionRejection.NoHeader : PositionRejection.SeveralTables);
        }

        // Zuerst ohne Rabatt und Zuschläge. Geht die Rechnung so auf, sind
        // solche Zeilen nur ein Hinweis – es sei denn, unter ihnen steht keine
        // sichere Summe mehr, die das bestätigt.
        PositionDetectionResult plain = DetectTable(lines, headers, headerLines, totals, null, smallBusiness);
        DocumentAllowanceSection? section = DocumentAllowanceSection.Find(lines, headerLines[0], totals);

        return section is null || (plain.HasPositions && HasHighTotal(section.Totals))
            ? plain
            : DetectTable(
                lines, headers, headerLines, WithDerivedNet(section.Totals), section, smallBusiness);
    }

    /// <summary>Der erste Kopf einer Positionstabelle, falls es einen gibt.</summary>
    public static PdfTextLine? FindHeader(IReadOnlyList<PdfTextLine> lines)
        => PositionTableHeader.JoinTwoLineHeaders(lines).Find(line => PositionTableHeader.TryBuildHeader(line) is not null);

    /// <summary>
    /// Manche Rechnungen nennen nach Rabatt oder Versand gleich die Steuer.
    /// Der Nettobetrag ist dann der Gesamtbetrag ohne Steuer; bestätigen muss
    /// ihn die Rechenprobe wie jeden gelesenen.
    /// </summary>
    private static DetectedTotals WithDerivedNet(DetectedTotals totals)
        => totals.Net is null && IsHigh(totals.Tax) && IsHigh(totals.Gross)
            ? totals with { Net = totals.Gross! with { Value = totals.Gross.Value - totals.Tax!.Value } }
            : totals;

    private static bool HasHighTotal(DetectedTotals totals)
        => IsHigh(totals.Net) || IsHigh(totals.Tax) || IsHigh(totals.Gross) || IsHigh(totals.Payable);

    /// <summary>
    /// Liest die Tabelle einmal. Mit <paramref name="section"/> gehören Rabatt
    /// und Zuschläge auf die ganze Rechnung zur Rechenprobe, die dann auf den
    /// Cent aufgehen muss.
    /// </summary>
    private static PositionDetectionResult DetectTable(
        IReadOnlyList<PdfTextLine> lines,
        HeaderLayout[] headers,
        PdfTextLine[] headerLines,
        DetectedTotals totals,
        DocumentAllowanceSection? section,
        bool smallBusiness)
    {
        HeaderLayout header = headers[0];
        decimal? documentVatRate = smallBusiness ? 0m : ResolveDocumentVatRate(header, totals);

        if (!header.Has(ColumnRole.Vat) && documentVatRate is null)
        {
            return PositionDetectionResult.Rejected(PositionRejection.VatRateUnclear);
        }

        PdfTextLine[] following = PositionTablePages.Body(lines, headerLines);
        var detected = new List<DetectedInvoiceLine>();
        var numbers = new HashSet<int>();
        var group = new PositionGroup();
        int boundaryIndex = -1;
        bool endsWithSubtotal = false;
        double lastConsumedTop = header.Line.Top;
        PdfTextLine currentHeader = header.Line;
        bool startsPage = false;

        for (int index = 0; index < following.Length; index++)
        {
            PdfTextLine line = following[index];

            if (headerLines.Contains(line))
            {
                // Ein Übertrag kann auch über dem wiederholten Kopf stehen.
                if (LinesAbove(line).Any(above => PositionGroup.IsCarry(above.Text)
                                                  && !group.IsRunningTotal(above.Text)))
                {
                    return PositionDetectionResult.Rejected(PositionRejection.CarryMismatch);
                }

                currentHeader = line;
                lastConsumedTop = line.Top;
                startsPage = true;
                continue;
            }

            // Nur unmittelbar unter dem Kopf und nur einmal: Die Währungszeile
            // gehört zur Beschriftung, nicht zum Tabellenkörper.
            if ((index == 0 || following[index - 1] == currentHeader)
                && PositionRowReader.IsCurrencyRow(line, header, currentHeader.Top))
            {
                continue;
            }

            bool isBoundary = IsEndBoundary(line.Text, header.IsSigned)
                || (section?.StartsWith(line, detected.Sum(NetAmount)) == true && !TableContinuesAfter(index));
            bool isSubtotal = group.TryClose(line.Text) || group.IsRunningTotal(line.Text);

            // „Zwischensumme“ beendet eine Gruppe oder die ganze Tabelle. Den
            // Unterschied macht, ob die Tabelle danach noch weitergeht.
            if (isSubtotal
                && (!isBoundary || TableContinuesAfter(index))
                && !PositionGroup.IsCarry(line.Text))
            {
                continue;
            }

            if (isBoundary)
            {
                boundaryIndex = index;
                endsWithSubtotal = isSubtotal;
                break;
            }

            if (PositionRowReader.TryReadPrimaryLine(
                    line, header, documentVatRate, detected.Count + 1,
                    out DetectedInvoiceLine item))
            {
                // Auf der neuen Seite muss die Zählung weitergehen. Eine Lücke
                // hieße, dass am Seitenende eine Position fehlt.
                if (!numbers.Add(item.Number)
                    || (startsPage && detected.Count > 0 && item.Number != NextNumber(detected)))
                {
                    return PositionDetectionResult.Rejected(PositionRejection.NumberingBroken);
                }

                startsPage = false;

                detected.Add(item);
                group.Add(NetAmount(item));
                lastConsumedTop = line.Top;
                continue;
            }

            if (PositionGroup.IsCarry(line.Text))
            {
                if (!group.IsRunningTotal(line.Text))
                {
                    return PositionDetectionResult.Rejected(PositionRejection.CarryMismatch);
                }

                if (TableContinuesAfter(index))
                {
                    continue;
                }

                // Alle Positionen sind gelesen, nur die Summen stehen auf der
                // nächsten Seite.
                boundaryIndex = index;
                break;
            }

            if (startsPage && group.RepeatsHeading(line.Text))
            {
                continue;
            }

            if (HasPrimaryLine(following.Skip(index + 1).Take(1)) && group.TryOpen(line.Text))
            {
                continue;
            }

            if (group.HasPositions
                && !(smallBusiness && SmallBusinessNoteDetector.IsNote(line.Text))
                && PositionRowReader.TryReadDescriptionContinuation(
                    line, header, lastConsumedTop, out string continuation))
            {
                DetectedInvoiceLine previous = detected[^1];
                string description = string.IsNullOrWhiteSpace(previous.Description)
                    ? continuation
                    : previous.Description + " " + continuation;

                detected[^1] = previous with
                {
                    Description = description,
                    Evidence = [.. previous.Evidence, line.Text],
                };
                lastConsumedTop = line.Top;
                continue;
            }

            // Unter dem Tabellenteil einer Seite dürfen Hinweise stehen, wenn
            // die Tabelle weitergeht und keine der Zeilen einen Betrag nennt.
            int nextHeader = Array.FindIndex(following, index, headerLines.Contains);

            if (detected.Count > 0
                && nextHeader >= 0
                && !following[index..nextHeader].Any(PositionTablePages.HasAmount))
            {
                index = nextHeader - 1;
                continue;
            }

            // Zwischen Kopf und Summengrenze wird keine inhaltliche Zeile
            // übersprungen. Was weder Position noch Fortsetzung ist, macht
            // die scheinbar vollständige Tabelle unzuverlässig.
            return PositionDetectionResult.Rejected(PositionRejection.LineNotUnderstood);
        }

        if (detected.Count == 0 || boundaryIndex < 0 || group.IsOpen)
        {
            return PositionDetectionResult.Rejected(PositionRejection.EndNotFound);
        }

        // Eine Zwischensumme darf keine späteren Positionen verstecken. Auch
        // ein zweiter Tabellenkörper wird so verworfen, mit und ohne Kopf.
        if (TableContinuesAfter(boundaryIndex))
        {
            return PositionDetectionResult.Rejected(PositionRejection.PositionsAfterEnd);
        }

        // Andere Seiten dürfen Begleittext enthalten, aber keinen zweiten
        // Tabellenkörper ohne eigenen Kopf. Geprüft wird ausschließlich mit
        // derselben Spaltengeometrie und derselben vollständigen Zeilenlogik;
        // ein beliebiger Text in der Beschreibungsspalte ist kein Verdacht.
        if (HasPrimaryLine(lines.Where(line => headerLines.All(h => h.PageNumber != line.PageNumber)))
            || headerLines.Skip(1).Any(repeated => HasPrimaryLine(LinesAbove(repeated))))
        {
            return PositionDetectionResult.Rejected(PositionRejection.PositionsAfterEnd);
        }

        IReadOnlyList<DetectedAllowanceCharge>? allowancesAndCharges = section is null
            ? []
            : section.Reconcile(
                following[boundaryIndex], endsWithSubtotal, detected, detected.Sum(NetAmount));

        if (allowancesAndCharges is null)
        {
            return PositionDetectionResult.Rejected(PositionRejection.AllowanceMismatch);
        }

        if (!PassesDocumentTotalsGate(
                detected, allowancesAndCharges, totals, smallBusiness,
                section is null ? DocumentTotalTolerance : 0m))
        {
            return PositionDetectionResult.Rejected(PositionRejection.TotalsMismatch);
        }

        return new PositionDetectionResult
        {
            Lines = detected,
            PageNumber = header.Line.PageNumber,
            HeaderText = header.Line.Text,
            AllowancesAndCharges = allowancesAndCharges,
            Totals = section?.Totals,
        };

        bool HasPrimaryLine(IEnumerable<PdfTextLine> candidates)
            => candidates.Any(line => PositionRowReader.TryReadPrimaryLine(
                line, header, documentVatRate, detected.Count + 1, out _));

        bool TableContinuesAfter(int index)
            => following.Skip(index + 1).Any(headerLines.Contains)
               || HasPrimaryLine(following.Skip(index + 1));

        IEnumerable<PdfTextLine> LinesAbove(PdfTextLine repeated)
            => lines.Where(line => line.PageNumber == repeated.PageNumber && line.Top < repeated.Top);
    }

    /// <summary>Die nächste Nummer in derselben Schrittweite, etwa 3 nach 1, 2 oder 30 nach 10, 20.</summary>
    private static int NextNumber(List<DetectedInvoiceLine> detected)
        => (2 * detected[^1].Number) - (detected.Count > 1 ? detected[^2].Number : 0);

    private static decimal NetAmount(DetectedInvoiceLine line)
        => Amounts.Round((line.Quantity * line.NetUnitPrice) - line.AllowanceAmount);

    /// <summary>
    /// Der Steuersatz für Tabellen ohne eigene Steuerspalte.
    ///
    /// Es gibt genau zwei Wege, und beide verlangen **einen einzigen**
    /// Dokumentsteuersatz von 7 oder 19 Prozent:
    ///
    /// * ein zweifelsfrei gelesener Satz, oder
    /// * ein unsicher gelesener Satz, den die Dokumentsummen bestätigen.
    ///
    /// **Warum der zweite Weg nötig ist:** Der <c>TotalsDetector</c> vergibt
    /// für Steuersätze nie die Stufe <c>High</c> – ein Prozentwert in einer
    /// Zeile mit Steuerbezug ist für sich genommen eben nicht zweifelsfrei.
    /// Ohne diesen Weg wäre der Rückfall unerreichbar und jede Rechnung ohne
    /// Steuerspalte ergäbe null Positionen.
    ///
    /// **Warum das nichts lockert:** Ein unsicherer Satz genügt nach wie vor
    /// nicht. Er wird nur verwendet, wenn er sich aus den sicher gelesenen
    /// Dokumentsummen nachrechnen lässt. Danach greift unverändert
    /// <see cref="PassesDocumentTotalsGate"/> und misst die erkannten
    /// Positionen an denselben Summen. Beides zusammen ergibt eine
    /// zweistufige Beweiskette – und nicht ein „Medium reicht jetzt“.
    /// </summary>
    private static decimal? ResolveDocumentVatRate(
        HeaderLayout header,
        DetectedTotals totals)
    {
        if (header.Has(ColumnRole.Vat) || totals.VatRates.Count != 1)
        {
            return null;
        }

        DetectedValue<decimal> rate = totals.VatRates[0];

        if (rate.Value is not (7m or 19m))
        {
            return null;
        }

        return rate.Confidence switch
        {
            DetectionConfidence.High => rate.Value,
            DetectionConfidence.Medium when IsConfirmedByTotals(rate.Value, totals) => rate.Value,
            _ => null,
        };
    }

    /// <summary>
    /// Rechnet einen unsicher gelesenen Steuersatz gegen die Dokumentsummen
    /// nach.
    ///
    /// Alle drei Summen müssen zweifelsfrei gelesen sein – eine Bestätigung
    /// ist nur so viel wert wie die Zahlen, die sie tragen. Gerundet und
    /// verglichen wird mit den vorhandenen Mitteln: <see cref="Amounts.Round"/>
    /// und <see cref="DocumentTotalTolerance"/>. Eine eigene Rundungs- oder
    /// Toleranzdefinition an dieser Stelle wäre der Anfang zweier Wahrheiten.
    /// </summary>
    private static bool IsConfirmedByTotals(decimal rate, DetectedTotals totals)
    {
        if (!IsHigh(totals.Net) || !IsHigh(totals.Tax) || !IsHigh(totals.Gross))
        {
            return false;
        }

        decimal net = totals.Net!.Value;
        decimal tax = totals.Tax!.Value;
        decimal gross = totals.Gross!.Value;

        return Math.Abs(tax - Amounts.Round(net * rate / 100m)) <= DocumentTotalTolerance
               && Math.Abs(gross - (net + tax)) <= DocumentTotalTolerance;
    }

    /// <summary>
    /// Misst die Positionen an den sicher erkannten Dokumentsummen.
    ///
    /// Ohne Umsatzsteuer sind Netto, Brutto und Zahlbetrag gleich. Nur dann
    /// genügt einer davon als Maßstab; passen müssen immer alle erkannten.
    /// </summary>
    private static bool PassesDocumentTotalsGate(
        List<DetectedInvoiceLine> detected,
        IReadOnlyList<DetectedAllowanceCharge> allowancesAndCharges,
        DetectedTotals document,
        bool smallBusiness,
        decimal tolerance)
    {
        var lines = new List<InvoiceLine>(detected.Count);

        foreach (DetectedInvoiceLine item in detected)
        {
            // Für die reine Rechenprobe ist die Mengeneinheit bedeutungslos –
            // gerechnet wird über Menge und Einzelpreis. Nennt die Rechnung
            // keine Einheit, steht hier deshalb ein Platzhalter, der diese
            // Methode nie verlässt. Er wird nirgends gespeichert, nirgends
            // angezeigt und wandert nicht in den Entwurf; dort bleibt die
            // Einheit ausdrücklich leer.
            UnitCode unit = UnitCode.Piece;

            if (item.UnitCode is { } code && !UnitCode.TryParse(code, out unit))
            {
                return false;
            }

            lines.Add(new InvoiceLine(
                item.Number, item.Name, item.Quantity, unit, item.NetUnitPrice,
                item.VatCategory, item.VatRate, item.Description,
                AllowanceAmount: item.AllowanceAmount));
        }

        InvoiceTotals calculated = InvoiceCalculator.Calculate(
            lines,
            [.. allowancesAndCharges.Select(item => new DocumentAllowanceCharge(
                item.IsCharge, item.Amount, item.Reason, item.VatCategory, item.VatRate))],
            0m, 0m);
        bool hasHighNet = IsHigh(document.Net);
        bool hasHighTaxAndGross = IsHigh(document.Tax) && IsHigh(document.Gross);

        bool hasAnyHighTotal = hasHighNet || IsHigh(document.Gross) || IsHigh(document.Payable);

        if (!hasHighNet && !hasHighTaxAndGross && !(smallBusiness && hasAnyHighTotal))
        {
            return false;
        }

        return MatchesIfHigh(document.Net, calculated.TaxBasisTotal, tolerance)
               && MatchesIfHigh(document.Tax, calculated.TaxTotal, tolerance)
               && MatchesIfHigh(document.Gross, calculated.GrandTotal, tolerance)
               && MatchesIfHigh(document.Payable, calculated.DuePayableAmount, tolerance);
    }

    private static bool IsHigh(DetectedValue<decimal>? value)
        => value?.Confidence == DetectionConfidence.High;

    private static bool MatchesIfHigh(
        DetectedValue<decimal>? value, decimal calculated, decimal tolerance)
        => !IsHigh(value) || Math.Abs(value!.Value - calculated) <= tolerance;

    private static bool IsEndBoundary(string text, bool signed)
    {
        string lower = text.ToLowerInvariant();

        return EndMarkers.Any(marker => lower.Contains(marker, StringComparison.Ordinal))
               || TotalsDetector.IsPlainSumLine(text, signed);
    }
}
