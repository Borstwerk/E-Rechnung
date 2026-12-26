using System.Text.RegularExpressions;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Erkennt Netto, Umsatzsteuer, Brutto, Zahlbetrag und die Steuersätze.
///
/// Beträge werden ausschließlich über Schlüsselwörter zugeordnet. Alle
/// Fundstellen werden zunächst als Kandidaten gesammelt. Dadurch kann ein
/// ausdrückliches "Gesamt Netto" einen früheren Einzelpreis schlagen, ohne
/// pauschal den letzten Betrag der Seite zu wählen.
/// </summary>
internal static partial class TotalsDetector
{
    private const double TotalsBlockMaximumHeightInPoints = 50;
    private const decimal ArithmeticTolerance = 0.02m;

    private static readonly TotalLabel[] Labels =
    [
        new("zahlbetrag", TotalKind.Payable, LabelStrength.Explicit),
        new("zu zahlen", TotalKind.Payable, LabelStrength.Explicit),
        new("zahlungsbetrag", TotalKind.Payable, LabelStrength.Explicit),

        new("gesamt brutto", TotalKind.Gross, LabelStrength.Explicit),
        new("gesamtbetrag", TotalKind.Gross, LabelStrength.Explicit),
        new("rechnungsbetrag", TotalKind.Gross, LabelStrength.Explicit),
        new("gesamtsumme", TotalKind.Gross, LabelStrength.Explicit),
        new("endbetrag", TotalKind.Gross, LabelStrength.Explicit),
        new("brutto", TotalKind.Gross, LabelStrength.Normal),

        new("umsatzsteuer", TotalKind.Tax, LabelStrength.Explicit),
        new("mehrwertsteuer", TotalKind.Tax, LabelStrength.Explicit),
        new("mwst", TotalKind.Tax, LabelStrength.Explicit),
        new("ust.", TotalKind.Tax, LabelStrength.Explicit),

        new("gesamt netto", TotalKind.Net, LabelStrength.Explicit),
        new("summe netto", TotalKind.Net, LabelStrength.Explicit),
        new("nettosumme", TotalKind.Net, LabelStrength.Explicit),
        new("nettobetrag", TotalKind.Net, LabelStrength.Explicit),
        new("zwischensumme", TotalKind.Net, LabelStrength.Normal),
        new("netto", TotalKind.Net, LabelStrength.Weak),
    ];

    /// <summary>
    /// Beschriftungen, die nur gelten, wenn die Seite die jeweilige Summe
    /// nicht schon mit einem Begriff aus <see cref="Labels"/> nennt. So kann
    /// eine Ergänzung nie eine bisher richtige Erkennung verschieben.
    /// </summary>
    private static readonly TotalLabel[] FallbackLabels =
    [
        new("endsumme", TotalKind.Gross, LabelStrength.Explicit),
        new("ust", TotalKind.Tax, LabelStrength.Explicit),
        new("summe", TotalKind.Net, LabelStrength.Explicit),
    ];

    private enum TotalKind { Net, Tax, Gross, Payable }

    private enum LabelStrength { Weak, Normal, Explicit }

    /// <param name="lines">Die Textzeilen.</param>
    /// <param name="signed">
    /// Behalten die Beträge ihr Minus? Nur bei Storno, Korrektur und
    /// Gutschrift; sonst wäre ein Strich vor dem Betrag oft nur Gestaltung.
    /// </param>
    public static DetectedTotals Detect(IReadOnlyList<PdfTextLine> lines, bool signed = false)
    {
        var candidates = new List<TotalCandidate>();
        var rates = new List<DetectedValue<decimal>>();

        foreach (PdfTextLine line in lines)
        {
            CollectAmount(line, candidates, signed);
            CollectVatRates(line, rates);
        }

        AddFallbacks(lines, candidates, signed);

        return new DetectedTotals
        {
            Net = Select(candidates, TotalKind.Net),
            Tax = Select(candidates, TotalKind.Tax),
            Gross = Select(candidates, TotalKind.Gross),
            Payable = Select(candidates, TotalKind.Payable),
            VatRates = rates,
        };
    }

    /// <summary>
    /// Nennt die Zeile die Steuer, den Gesamtbetrag oder den Zahlbetrag? Damit
    /// endet der Teil der Rechnung, der den Nettobetrag bestimmt.
    /// </summary>
    public static bool IsTaxOrGrossLine(string text)
        => DetectionParsers.TryParseLastAmount(text, out _)
           && !NetSumLine().IsMatch(text)
           && (FindLabel(text) is { Kind: not TotalKind.Net }
               || MatchesFallback(TotalKind.Tax, text)
               || MatchesFallback(TotalKind.Gross, text));

    private static TotalLabel? FindLabel(string text)
    {
        string lower = text.ToLowerInvariant();

        return Labels
            .Where(candidate => lower.Contains(candidate.Text, StringComparison.Ordinal))
            .OrderByDescending(candidate => candidate.Strength)
            .ThenByDescending(candidate => candidate.Text.Length)
            .FirstOrDefault();
    }

    private static void CollectAmount(
        PdfTextLine line, List<TotalCandidate> candidates, bool signed)
    {
        TotalLabel? label = FindLabel(line.Text);

        if (label is null
            || !DetectionParsers.TryParseLastAmount(line.Text, signed, out decimal amount)
            || HasPositionOrUnitPriceContext(line.Text)
            || IsCashDiscountLine(line.Text))
        {
            return;
        }

        candidates.Add(new TotalCandidate(
            label.Kind, amount, label.Text, label.Strength,
            line.PageNumber, line.Top, line.Text));
    }

    /// <summary>
    /// Ergänzt Summen aus <see cref="FallbackLabels"/>.
    ///
    /// „Summe“ sagt nicht, ob netto oder brutto gemeint ist, und „USt“ steht
    /// auch in Bezeichnungen wie „Voranmeldung USt“. Beide zählen deshalb nur,
    /// wenn Netto, Steuer und Gesamtbetrag desselben Summenblocks aufgehen.
    /// </summary>
    private static void AddFallbacks(
        IReadOnlyList<PdfTextLine> lines, List<TotalCandidate> candidates, bool signed)
    {
        var found = new List<TotalCandidate>();

        foreach (TotalLabel label in FallbackLabels.Where(label => candidates
                     .Where(candidate => candidate.Kind == label.Kind)
                     .All(candidate => IsUnrelatedSubtotal(candidate, candidates))))
        {
            foreach (PdfTextLine line in lines)
            {
                if (MatchesFallback(label.Kind, line.Text, signed)
                    && !HasPositionOrUnitPriceContext(line.Text)
                    && !IsCashDiscountLine(line.Text)
                    && DetectionParsers.TryParseLastAmount(line.Text, signed, out decimal amount))
                {
                    found.Add(new TotalCandidate(
                        label.Kind, amount, label.Text, label.Strength,
                        line.PageNumber, line.Top, line.Text));
                }
            }
        }

        TotalCandidate[] all = [.. candidates, .. found];

        candidates.AddRange(found.Where(candidate =>
            candidate.Kind == TotalKind.Gross || IsPartOfCoherentNetTaxGross(candidate, all)));
    }

    /// <summary>
    /// Zwischensummen von Gruppen gehen nicht mit Steuer und Gesamtbetrag auf.
    /// Sie dürfen die eigentliche Nettosumme deshalb nicht verdecken.
    /// </summary>
    private static bool IsUnrelatedSubtotal(TotalCandidate candidate, List<TotalCandidate> all)
        => candidate is { Kind: TotalKind.Net, Strength: not LabelStrength.Explicit }
           && !IsPartOfCoherentNetTaxGross(candidate, all);

    private static bool MatchesFallback(TotalKind kind, string text, bool signed = false) => kind switch
    {
        TotalKind.Net => IsPlainSumLine(text, signed) && PlainSumLine().Match(text) is { Success: true } match
                         && match.Groups["art"].Value.Equals("summe", StringComparison.OrdinalIgnoreCase),
        TotalKind.Tax => TaxWord().IsMatch(text),
        TotalKind.Gross => IsPlainSumLine(text, signed) && PlainSumLine().Match(text) is { Success: true } match
                           && match.Groups["art"].Value.Equals("endsumme", StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    /// <summary>
    /// Besteht die Zeile nur aus „Summe“ oder „Endsumme“ und einem Betrag?
    /// Eine Position, deren Bezeichnung so beginnt, trägt weitere Zellen und
    /// fällt nicht darunter.
    /// </summary>
    public static bool IsPlainSumLine(string text, bool signed = false)
        => PlainSumLine().Match(text) is { Success: true } match
           && (signed || !match.Groups["minus"].Success);

    /// <summary>
    /// Ein Betrag neben „Skonto“ ist das, was bei schneller Zahlung zu zahlen
    /// wäre – nicht der Betrag dieser Rechnung.
    /// </summary>
    private static bool IsCashDiscountLine(string text)
        => text.Contains("skonto", StringComparison.OrdinalIgnoreCase);

    private static DetectedValue<decimal>? Select(
        IReadOnlyList<TotalCandidate> allCandidates, TotalKind kind)
    {
        TotalCandidate[] candidates = [.. allCandidates.Where(candidate => candidate.Kind == kind)];

        if (candidates.Length == 0)
        {
            return null;
        }

        LabelStrength strongest = candidates.Max(candidate => candidate.Strength);
        TotalCandidate[][] values =
        [
            .. candidates
                .Where(candidate => candidate.Strength == strongest)
                .GroupBy(candidate => candidate.Amount)
                .Select(group => group.ToArray()),
        ];

        TotalCandidate? selected;

        if (values.Length == 1)
        {
            selected = BestOccurrence(values[0], allCandidates);
        }
        else
        {
            var scored = values
                .Select(group => new
                {
                    Candidate = BestOccurrence(group, allCandidates),
                    Score = group.Max(candidate => CoherenceScore(candidate, allCandidates)),
                })
                .ToArray();
            int best = scored.Max(item => item.Score);
            var winners = scored.Where(item => item.Score == best).ToArray();

            selected = winners.Length == 1 ? winners[0].Candidate : null;
        }

        if (selected is null)
        {
            return null;
        }

        DetectionConfidence confidence = selected.Strength == LabelStrength.Weak
            ? DetectionConfidence.Medium
            : DetectionConfidence.High;

        return new DetectedValue<decimal>(
            selected.Amount, confidence, selected.Source,
            $"Deterministisch ausgewählte Summenfundstelle mit \"{selected.Keyword}\".");
    }

    private static TotalCandidate BestOccurrence(
        IReadOnlyList<TotalCandidate> candidates,
        IReadOnlyList<TotalCandidate> allCandidates)
        => candidates
            .OrderByDescending(candidate => CoherenceScore(candidate, allCandidates))
            .ThenBy(candidate => candidate.PageNumber)
            .ThenBy(candidate => candidate.Top)
            .First();

    private static int CoherenceScore(
        TotalCandidate candidate, IReadOnlyList<TotalCandidate> allCandidates)
    {
        TotalCandidate[] nearby =
        [
            .. allCandidates.Where(other =>
                other != candidate
                && other.PageNumber == candidate.PageNumber
                && other.Kind != candidate.Kind
                && Math.Abs(other.Top - candidate.Top) <= TotalsBlockMaximumHeightInPoints),
        ];

        int distinctKinds = nearby.Select(other => other.Kind).Distinct().Count();
        bool arithmetic = IsPartOfCoherentNetTaxGross(candidate, allCandidates);

        return distinctKinds + (arithmetic ? 3 : 0);
    }

    private static bool IsPartOfCoherentNetTaxGross(
        TotalCandidate candidate, IReadOnlyList<TotalCandidate> allCandidates)
    {
        TotalCandidate[] samePage =
        [
            .. allCandidates.Where(other => other.PageNumber == candidate.PageNumber),
        ];

        foreach (TotalCandidate net in samePage.Where(other => other.Kind == TotalKind.Net))
        {
            foreach (TotalCandidate tax in samePage.Where(other => other.Kind == TotalKind.Tax))
            {
                foreach (TotalCandidate gross in samePage.Where(other => other.Kind == TotalKind.Gross))
                {
                    double topSpan = new[] { net.Top, tax.Top, gross.Top }.Max()
                                     - new[] { net.Top, tax.Top, gross.Top }.Min();

                    if (topSpan <= TotalsBlockMaximumHeightInPoints
                        && Math.Abs(net.Amount + tax.Amount - gross.Amount) <= ArithmeticTolerance
                        && (candidate == net || candidate == tax || candidate == gross))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool HasPositionOrUnitPriceContext(string text)
    {
        string lower = text.ToLowerInvariant();

        return lower.Contains("/ je", StringComparison.Ordinal)
               || lower.Contains(" je ", StringComparison.Ordinal)
               || lower.Contains(" pro ", StringComparison.Ordinal)
               || lower.Contains("einzelpreis", StringComparison.Ordinal)
               || lower.Contains("stückpreis", StringComparison.Ordinal)
               || lower.Contains("stueckpreis", StringComparison.Ordinal)
               || lower.Contains("stundenpreis", StringComparison.Ordinal)
               || MultiplicationExpression().IsMatch(lower);
    }

    private static void CollectVatRates(PdfTextLine line, List<DetectedValue<decimal>> rates)
    {
        if (!HasTaxContext(line.Text))
        {
            return;
        }

        foreach (Match match in DetectionParsers.Percentage().Matches(line.Text))
        {
            if (!DetectionParsers.TryParseGermanDecimal(match.Groups["satz"].Value, out decimal rate)
                || rate is < 0 or > 30
                || rates.Any(existing => existing.Value == rate))
            {
                continue;
            }

            rates.Add(new DetectedValue<decimal>(
                rate, DetectionConfidence.Medium, line.Text,
                "Prozentwert in einer Zeile mit Steuerbezug."));
        }
    }

    private static bool HasTaxContext(string line)
    {
        string lower = line.ToLowerInvariant();

        bool mentionsTax =
            lower.Contains("umsatzsteuer", StringComparison.Ordinal)
            || lower.Contains("mehrwertsteuer", StringComparison.Ordinal)
            || lower.Contains("mwst", StringComparison.Ordinal)
            || lower.Contains("ust", StringComparison.Ordinal)
            || lower.Contains("steuersatz", StringComparison.Ordinal);

        bool mentionsDiscount =
            lower.Contains("rabatt", StringComparison.Ordinal)
            || lower.Contains("skonto", StringComparison.Ordinal)
            || lower.Contains("nachlass", StringComparison.Ordinal);

        return mentionsTax && !mentionsDiscount;
    }

    private sealed record TotalLabel(
        string Text, TotalKind Kind, LabelStrength Strength);

    private sealed record TotalCandidate(
        TotalKind Kind,
        decimal Amount,
        string Keyword,
        LabelStrength Strength,
        int PageNumber,
        double Top,
        string Source);

    [GeneratedRegex(@"\b\d+(?:[.,]\d+)?\s*[x×]\s*\d", RegexOptions.CultureInvariant)]
    private static partial Regex MultiplicationExpression();

    [GeneratedRegex(
        @"^\s*(?<art>summe|endsumme)\s*:?\s*(?<minus>[-−–]\s?)?(?:€|EUR)?\s*(?<minus>[-−–]\s?)?\d[\d.]*,\d{2}\s*(?:€|EUR)?(?<minus>[-−–])?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PlainSumLine();

    /// <summary>„Gesamtsumme netto“ nennt den Nettobetrag, nicht den Gesamtbetrag.</summary>
    [GeneratedRegex(
        @"^\s*(?:gesamtsumme|gesamtbetrag|rechnungsbetrag)\s*\(?netto\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NetSumLine();

    /// <summary>„USt“ als eigenes Wort, nicht als Teil von „August“ oder „USt-IdNr.“.</summary>
    [GeneratedRegex(
        @"\bust\b(?!\.?\s*-?\s*id)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TaxWord();
}
