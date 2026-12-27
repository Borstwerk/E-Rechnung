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

    /// <summary>Der erste Kopf der gelesenen Tabelle.</summary>
    public PdfTextLine? HeaderLine { get; init; }

    /// <summary>Die Zeile, mit der die Positionen enden.</summary>
    public PdfTextLine? EndLine { get; init; }

    public bool HasPositions => Lines.Count > 0;

    /// <summary>Rabatt und Zuschläge auf die ganze Rechnung, die in der Rechenprobe aufgehen.</summary>
    public IReadOnlyList<DetectedAllowanceCharge> AllowancesAndCharges { get; init; } = [];

    /// <summary>
    /// Die Summen unterhalb von Rabatt und Zuschlägen, falls es solche gibt.
    /// Sie stammen allein aus der PDF; aus Positionen wird nichts korrigiert.
    /// </summary>
    public DetectedTotals? Totals { get; init; }

    /// <summary>Die Zeile, an der das Lesen gescheitert ist, falls es an einer einzelnen lag.</summary>
    public string? RejectedLine { get; init; }

    /// <summary>Die Nummern der Spalten „Nicht verwenden“, unter denen ein Betrag steht.</summary>
    public IReadOnlyList<int> IgnoredAmounts { get; init; } = [];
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

    /// <param name="lines">Alle Textzeilen des Dokuments.</param>
    /// <param name="totals">Die unabhängig erkannten Dokumentsummen.</param>
    /// <param name="exemption">
    /// Der genannte Grund, aus dem keine Steuer anfällt
    /// (<see cref="ExemptionNoteDetector"/>). Er gilt für Positionen mit 0 %.
    /// </param>
    /// <param name="signed">
    /// Dürfen Mengen und Beträge ein Minus tragen? Nur bei Storno, Korrektur
    /// und Gutschrift.
    /// </param>
    public static PositionDetectionResult Detect(
        IReadOnlyList<PdfTextLine> lines,
        DetectedTotals totals,
        VatCategory? exemption = null,
        bool signed = false)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(totals);

        if (lines.Count == 0)
        {
            return PositionDetectionResult.Empty;
        }

        PositionDetectionResult result = DetectBelowKnownHeaders(lines, totals, exemption, signed);

        return result.HasPositions
            ? result
            : MarginColumn.ReadWithout(
                lines, rest => DetectBelowKnownHeaders(rest, totals, exemption, signed)) ?? result;
    }

    private static PositionDetectionResult DetectBelowKnownHeaders(
        IReadOnlyList<PdfTextLine> lines, DetectedTotals totals, VatCategory? exemption, bool signed)
    {
        lines = PositionTableHeader.JoinHeaderRows(lines);

        HeaderLayout[] headers =
        [
            .. lines.Select(PositionTableHeader.TryBuildHeader)
                .Where(header => header is not null)
                .Cast<HeaderLayout>(),
        ];

        return DetectBelow(lines, headers, totals, exemption, signed);
    }

    /// <summary>
    /// Liest die Tabelle unter vorgegebenen Köpfen. Woher ein Kopf stammt,
    /// ändert an keiner Prüfung etwas.
    /// </summary>
    /// <param name="lines">Alle Textzeilen; mehrzeilige Köpfe sind schon zusammengesetzt.</param>
    /// <param name="headers">Der Kopf und seine Wiederholungen.</param>
    public static PositionDetectionResult DetectBelow(
        IReadOnlyList<PdfTextLine> lines,
        HeaderLayout[] headers,
        DetectedTotals totals,
        VatCategory? exemption,
        bool signed)
    {
        headers = [.. headers.Select(header => header with { IsSigned = signed })];

        PdfTextLine[] headerLines = [.. headers.Select(candidate => candidate.Line)];

        if (!PositionTablePages.FormOneTable(headerLines))
        {
            return PositionDetectionResult.Rejected(
                headers.Length == 0 ? PositionRejection.NoHeader : PositionRejection.SeveralTables);
        }

        // Zuerst ohne Rabatt und Zuschläge. Geht die Rechnung so auf, sind
        // solche Zeilen nur ein Hinweis – es sei denn, unter ihnen steht keine
        // sichere Summe mehr, die das bestätigt.
        PositionDetectionResult plain = DetectTable(lines, headers, totals, null, exemption);
        DocumentAllowanceSection? section = DocumentAllowanceSection.Find(lines, headerLines[0], totals);

        return section is null || (plain.HasPositions && HasHighTotal(section.Totals))
            ? plain
            : DetectTable(lines, headers, WithDerivedNet(section.Totals), section, exemption);
    }

    /// <summary>Der erste Kopf einer Positionstabelle, falls es einen gibt.</summary>
    public static PdfTextLine? FindHeader(IReadOnlyList<PdfTextLine> lines)
        => PositionTableHeader.JoinHeaderRows(lines)
            .Find(line => PositionTableHeader.TryBuildHeader(line) is not null);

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
        DetectedTotals totals,
        DocumentAllowanceSection? section,
        VatCategory? exemption)
    {
        HeaderLayout header = headers[0];
        var vat = new PositionVatBasis(ResolveDocumentVatRate(header, totals, exemption), exemption);

        if (!header.Has(ColumnRole.Vat) && vat.DocumentRate is null)
        {
            return PositionDetectionResult.Rejected(PositionRejection.VatRateUnclear);
        }

        var body = new PositionTableBody(lines, headers, vat, section);
        PositionRejection rejection = body.Read();

        if (rejection != PositionRejection.None)
        {
            return PositionDetectionResult.Rejected(rejection) with
            {
                RejectedLine = body.RejectedLine?.Text,
                IgnoredAmounts = body.IgnoredAmounts,
            };
        }

        IReadOnlyList<DetectedAllowanceCharge>? allowancesAndCharges = section is null
            ? []
            : section.Reconcile(body.EndLine, body.EndsWithSubtotal, body.Positions, body.NetTotal);

        if (allowancesAndCharges is null)
        {
            return PositionDetectionResult.Rejected(PositionRejection.AllowanceMismatch) with
            {
                IgnoredAmounts = body.IgnoredAmounts,
            };
        }

        if (!PassesDocumentTotalsGate(
                body.Positions, allowancesAndCharges, totals,
                section is null ? DocumentTotalTolerance : 0m))
        {
            return PositionDetectionResult.Rejected(PositionRejection.TotalsMismatch) with
            {
                IgnoredAmounts = body.IgnoredAmounts,
            };
        }

        return new PositionDetectionResult
        {
            Lines = body.Positions,
            PageNumber = header.Line.PageNumber,
            HeaderText = header.Line.Text,
            HeaderLine = header.Line,
            EndLine = body.EndLine,
            AllowancesAndCharges = allowancesAndCharges,
            Totals = section?.Totals,
            IgnoredAmounts = body.IgnoredAmounts,
        };
    }

    /// <summary>
    /// Der Steuersatz für Tabellen ohne eigene Steuerspalte.
    ///
    /// Null gilt, wenn das Dokument keine Umsatzsteuer ausweist und entweder
    /// 0 % als einzigen Satz oder gar keinen Satz, aber einen Grund dafür
    /// nennt (ER-071-DET-01). Den Kleinunternehmer erkennt schon der Hinweis.
    ///
    /// Sonst gibt es genau zwei Wege, und beide verlangen **einen einzigen**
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
        DetectedTotals totals,
        VatCategory? exemption)
    {
        if (exemption == VatCategory.Exempt)
        {
            return 0m;
        }

        if (header.Has(ColumnRole.Vat))
        {
            return null;
        }

        if (totals.Tax is null or { Value: 0m }
            && (totals.VatRates is [{ Value: 0m }] || (totals.VatRates.Count == 0 && exemption is not null)))
        {
            return 0m;
        }

        if (totals.VatRates.Count != 1)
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
        IReadOnlyList<DetectedInvoiceLine> detected,
        IReadOnlyList<DetectedAllowanceCharge> allowancesAndCharges,
        DetectedTotals document,
        decimal tolerance)
    {
        bool isTaxFree = detected.All(item => item.VatRate == 0m);

        // Ausgewiesene Steuer widerspricht einer Tabelle, in der nur 0 % steht –
        // auch dann, wenn der Betrag nicht sicher gelesen ist.
        if (isTaxFree && document.Tax is { Value: not 0m })
        {
            return false;
        }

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

        if (!hasHighNet && !hasHighTaxAndGross && !(isTaxFree && hasAnyHighTotal))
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
}
