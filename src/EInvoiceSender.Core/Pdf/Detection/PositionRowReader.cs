using System.Globalization;
using System.Text.RegularExpressions;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Liest eine Zeile der Positionstabelle und rechnet sie nach.</summary>
internal static partial class PositionRowReader
{
    private const double MaximumDescriptionContinuationDistanceInPoints = 24d;
    private const double MaximumCurrencyRowDistanceInPoints = 24d;

    private static readonly string[] DescriptionExclusions =
    [
        "bankverbindung",
        "iban",
        "bic",
        "swift",
        "rechnungsnummer",
        "rechnungsnr",
        "rechnungsdatum",
        "bestellnummer",
        "bestellnr",
        "kundennummer",
        "kundennr",
        "leistungsdatum",
        "fälligkeit",
        "fälligkeitsdatum",
        "zahlungsziel",
        "steuernummer",
        "ust-id",
        "ust id",
        "zahlungsbedingungen",
        "vielen dank",
    ];

    /// <summary>
    /// Erkennt die zweite Kopfzeile, die unter den Betragsspalten nur noch
    /// einmal die Währung nennt.
    ///
    /// Zugelassen ist ausschließlich der Euro, und zwar allein in
    /// Betragsspalten. Jeder andere Inhalt – eine fremde Währung, ein Zusatz
    /// wie „brutto“, ein Wort unter der Menge – wäre eine Aussage über die
    /// Tabelle, die hier niemand auswertet. Die Zeile gilt dann als nicht
    /// verstanden, und die Tabelle fällt.
    /// </summary>
    public static bool IsCurrencyRow(PdfTextLine line, HeaderLayout header, double headerTop)
        => line.Top - headerTop <= MaximumCurrencyRowDistanceInPoints
           && TryAssignCells(line, header, out IReadOnlyDictionary<ColumnRole, string> cells)
           && cells.Any(cell => cell.Value.Length > 0)
           && cells.Where(cell => cell.Value.Length > 0)
               .All(cell => cell.Value is "EUR" or "€"
                            && cell.Key is ColumnRole.UnitPrice or ColumnRole.LineTotal
                                or ColumnRole.LineVatAmount or ColumnRole.LineGrossTotal
                                or ColumnRole.Ignored);

    /// <summary>
    /// Die Nummern der Spalten „Nicht verwenden“, in denen diese Zeile einen
    /// Betrag nennt.
    /// </summary>
    public static IEnumerable<int> IgnoredAmounts(PdfTextLine line, HeaderLayout header)
        => Enumerable.Range(0, header.Columns.Count)
            .Where(index => header.Columns[index] is { Role: ColumnRole.Ignored } column
                            && AnyAmount().IsMatch(string.Join(' ', line.Tokens
                                .Where(token => token.Right > column.Minimum && token.Left < column.Maximum)
                                .Select(token => token.Text))));

    public static bool TryReadPrimaryLine(
        PdfTextLine line,
        HeaderLayout header,
        decimal? documentVatRate,
        int fallbackNumber,
        out DetectedInvoiceLine detected)
    {
        detected = null!;

        if (!TryAssignCells(line, header, out IReadOnlyDictionary<ColumnRole, string> cells))
        {
            return false;
        }

        string name = Cell(cells, ColumnRole.Description);
        string quantityText = Cell(cells, ColumnRole.Quantity);
        string priceText = Cell(cells, ColumnRole.UnitPrice);

        if (name.Length == 0 || quantityText.Length == 0 || priceText.Length == 0
            || !TryParseMoneyCell(priceText, PriceCell(), out decimal unitPrice)
            || unitPrice < 0m)
        {
            return false;
        }

        bool isNegative = false;

        if (header.IsSigned)
        {
            quantityText = DetectionParsers.WithoutMinus(quantityText, out isNegative);
        }

        if (!TryReadQuantityAndUnit(
                cells, header, quantityText, out decimal quantity, out string? unitCode))
        {
            return false;
        }

        quantity = isNegative ? -quantity : quantity;

        int number = fallbackNumber;

        if (header.Has(ColumnRole.Position)
            && (!int.TryParse(Cell(cells, ColumnRole.Position), NumberStyles.None,
                              CultureInfo.InvariantCulture, out number)
                || number <= 0))
        {
            return false;
        }

        decimal vatRate;

        if (documentVatRate == 0m)
        {
            // Nur bei § 19 UStG: Eine Steuerspalte darf leer sein oder null
            // nennen. Alles andere widerspricht dem Hinweis.
            if (!EmptyOrZeroRate().IsMatch(Cell(cells, ColumnRole.Vat)))
            {
                return false;
            }

            vatRate = 0m;
        }
        else if (header.Has(ColumnRole.Vat))
        {
            if (!TryParseVatRate(Cell(cells, ColumnRole.Vat), out vatRate))
            {
                return false;
            }
        }
        else if (documentVatRate is { } rate)
        {
            vatRate = rate;
        }
        else
        {
            return false;
        }

        decimal gross = quantity * unitPrice;
        decimal? explicitTotal = null;

        if (header.Has(ColumnRole.LineTotal))
        {
            if (!TryParseMoneyCell(Cell(cells, ColumnRole.LineTotal), header.IsSigned, out decimal parsedTotal))
            {
                return false;
            }

            explicitTotal = parsedTotal;
        }

        if (!TryReadAllowance(
                Cell(cells, ColumnRole.Allowance), header.AllowanceSign, gross, explicitTotal,
                out decimal allowance))
        {
            return false;
        }

        decimal lineNet = Amounts.Round(gross - allowance);

        if (explicitTotal is { } total && total != lineNet)
        {
            return false;
        }

        if (!PassesLineEvidence(cells, header, lineNet, vatRate))
        {
            return false;
        }

        detected = new DetectedInvoiceLine(
            number,
            name,
            null,
            quantity,
            unitCode,
            unitPrice,
            explicitTotal,
            documentVatRate == 0m ? VatCategory.Exempt : VatCategory.StandardRate,
            vatRate,
            [header.Line.Text, line.Text],
            allowance);

        return true;
    }

    /// <summary>
    /// Rechnet den Rabatt einer Position in einen Betrag um.
    ///
    /// Ob Prozent oder Euro gemeint sind, sagt das Zeichen in der Zelle oder
    /// im Kopf. Fehlt es, entscheidet der gedruckte Zeilenbetrag. Ohne ihn
    /// bliebe nur Raten, und die Tabelle fällt.
    /// </summary>
    private static bool TryReadAllowance(
        string text, string headerSign, decimal gross, decimal? total, out decimal allowance)
    {
        allowance = 0m;
        Match match = AllowanceCell().Match(text.Trim());

        if (!match.Success)
        {
            return false;
        }

        if (!match.Groups["wert"].Success)
        {
            return true;
        }

        string cellSign = match.Groups["zeichen"].Value switch
        {
            "" => string.Empty,
            "%" => "%",
            _ => "€",
        };

        if (!DetectionParsers.TryParseGermanDecimal(match.Groups["wert"].Value, out decimal value)
            || (cellSign.Length > 0 && headerSign.Length > 0 && cellSign != headerSign))
        {
            return false;
        }

        string sign = cellSign.Length > 0 ? cellSign : headerSign;

        if (value == 0m)
        {
            return true;
        }

        if (sign.Length == 0 && total is null)
        {
            return false;
        }

        var candidates = new List<decimal>();

        if (sign != "%")
        {
            candidates.Add(Amounts.Round(value));
        }

        // Manche Programme runden den Rabatt, andere den Zeilenbetrag.
        if (sign != "€")
        {
            candidates.Add(Amounts.Round(gross * value / 100m));
            candidates.Add(Amounts.Round(gross) - Amounts.Round(gross * (100m - value) / 100m));
        }

        // Bei negativer Menge mindert der Rabatt die Erstattung. Gerechnet wird
        // ohne Vorzeichen, der Betrag trägt danach das der Zeile.
        int direction = gross < 0m ? -1 : 1;
        decimal? found = candidates
            .Select(candidate => (decimal?)Math.Abs(candidate))
            .FirstOrDefault(candidate
                => candidate <= direction * gross
                   && (total is null || Amounts.Round(gross - (direction * candidate.Value)) == total));

        allowance = direction * (found ?? 0m);

        return found is not null;
    }

    /// <summary>
    /// Prüft die ausgeschriebenen Kontrollbeträge einer Position.
    ///
    /// **Diese Spalten werden geprüft und danach verworfen.** Sie wandern
    /// nicht in <see cref="DetectedInvoiceLine"/> und werden nie zu einem
    /// zweiten Rechnungsfeld – die fertige Rechnung entsteht weiterhin
    /// ausschließlich aus Menge, Einzelpreis und Steuersatz über den
    /// bestehenden Rechner.
    ///
    /// Ihr Wert liegt in der Gegenprobe: Eine Tabelle, deren eigene Beträge
    /// nicht zu ihren eigenen Mengen passen, ist nicht verstanden. Eine
    /// einzige Abweichung verwirft sie vollständig.
    ///
    /// Gerundet wird mit <see cref="Amounts.Round"/> – denselben Regeln wie in
    /// der Rechnung. Eine eigene Rundungsdefinition an dieser Stelle wäre der
    /// Anfang zweier Wahrheiten.
    /// </summary>
    private static bool PassesLineEvidence(
        IReadOnlyDictionary<ColumnRole, string> cells,
        HeaderLayout header,
        decimal lineNet,
        decimal vatRate)
    {
        decimal lineVat = Amounts.Round(lineNet * vatRate / 100m);

        if (header.Has(ColumnRole.LineVatAmount)
            && (!TryParseMoneyCell(Cell(cells, ColumnRole.LineVatAmount), header.IsSigned, out decimal parsedVat)
                || parsedVat != lineVat))
        {
            return false;
        }

        if (header.Has(ColumnRole.LineGrossTotal)
            && (!TryParseMoneyCell(Cell(cells, ColumnRole.LineGrossTotal), header.IsSigned, out decimal parsedGross)
                || parsedGross != lineNet + lineVat))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Liest Menge und Mengeneinheit einer Zeile.
    ///
    /// Die Einheit kann auf drei Wegen im Dokument stehen: in einer eigenen
    /// Spalte, unmittelbar hinter der Menge (<c>4,00 HUR</c>) oder gar nicht.
    /// Der Rückgabewert unterscheidet ausdrücklich zwischen „nicht angegeben“
    /// (<see langword="null"/>) und „angegeben, aber nicht verstanden“
    /// (<see langword="false"/>, also Tabelle verwerfen).
    ///
    /// Die zusammengesetzte Schreibweise wird **nur** ausgewertet, wenn es
    /// keine Einheitsspalte gibt. Gibt es eine, ist die Menge eine Menge; ein
    /// Wortanhang wäre dort ein unerwarteter Aufbau und kein Fund.
    /// </summary>
    private static bool TryReadQuantityAndUnit(
        IReadOnlyDictionary<ColumnRole, string> cells,
        HeaderLayout header,
        string quantityText,
        out decimal quantity,
        out string? unitCode)
    {
        quantity = 0m;
        unitCode = null;

        if (header.Has(ColumnRole.Unit))
        {
            string unitText = Cell(cells, ColumnRole.Unit);

            if (unitText.Length == 0 || !PositionUnits.TryMapUnit(unitText, out string mapped))
            {
                return false;
            }

            // „Stunden“ über der Menge und eine andere Einheit daneben widersprechen sich.
            if (header.QuantityUnitCode is { } counted && counted != mapped)
            {
                return false;
            }

            unitCode = mapped;

            return TryParseQuantity(quantityText, out quantity) && quantity > 0m;
        }

        if (TryParseQuantity(quantityText, out quantity))
        {
            // Nur eine Zahl: Die Rechnung nennt keine Mengeneinheit – es sei
            // denn, die Spalte selbst heißt schon „Stunden“.
            unitCode = header.QuantityUnitCode;

            return quantity > 0m;
        }

        Match combined = QuantityWithUnit().Match(quantityText.Trim());

        if (!combined.Success
            || !TryParseQuantity(combined.Groups["menge"].Value, out quantity)
            || quantity <= 0m)
        {
            return false;
        }

        // Hier steht eine Einheit. Verstehen wir sie nicht, ist das kein
        // Grund, sie für nicht vorhanden zu erklären – die Tabelle fällt.
        if (!PositionUnits.TryMapUnit(combined.Groups["einheit"].Value, out string suffix))
        {
            return false;
        }

        if (header.QuantityUnitCode is { } expected && expected != suffix)
        {
            return false;
        }

        unitCode = suffix;

        return true;
    }

    public static bool TryReadDescriptionContinuation(
        PdfTextLine line,
        HeaderLayout header,
        double previousTop,
        out string continuation)
    {
        continuation = string.Empty;

        double distance = line.Top - previousTop;

        if (distance <= 0d
            || distance > MaximumDescriptionContinuationDistanceInPoints
            || DescriptionExclusions.Any(marker =>
                line.Text.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!TryAssignCells(line, header, out IReadOnlyDictionary<ColumnRole, string> cells))
        {
            return false;
        }

        string description = Cell(cells, ColumnRole.Description);

        if (description.Length == 0
            || cells.Any(cell => cell.Key != ColumnRole.Description
                                 && cell.Value.Length > 0))
        {
            return false;
        }

        continuation = description;
        return true;
    }

    private static bool TryAssignCells(
        PdfTextLine line,
        HeaderLayout header,
        out IReadOnlyDictionary<ColumnRole, string> cells)
    {
        // „Nicht verwenden“ darf es mehrfach geben; der Inhalt zählt gemeinsam.
        var assigned = header.Columns.Select(column => column.Role).Distinct()
            .ToDictionary(role => role, _ => new List<PdfTextToken>());

        HeaderColumn description = header.Columns.Single(column => column.Role == ColumnRole.Description);

        foreach (PdfTextToken token in line.Tokens.OrderBy(token => token.Left))
        {
            // Ein langer Text endet nicht an der Mitte zur nächsten Spalte.
            // Schließt ein Wort lückenlos an die Bezeichnung an und bleibt vor
            // der nächsten Beschriftung, gehört es noch dazu.
            if (assigned[ColumnRole.Description] is [.., PdfTextToken previous]
                && token.Left - previous.Right <= PositionTableHeader.MaximumWordGapInPoints
                && token.Right < description.TextLimit)
            {
                assigned[ColumnRole.Description].Add(token);
                continue;
            }

            HeaderColumn[] matching =
            [
                .. header.Columns.Where(column => token.Left >= column.Minimum
                                                   && token.Right <= column.Maximum),
            ];

            if (matching.Length != 1)
            {
                cells = null!;
                return false;
            }

            assigned[matching[0].Role].Add(token);
        }

        cells = assigned.ToDictionary(
            pair => pair.Key,
            pair => string.Join(" ", pair.Value.Select(token => token.Text)).Trim());
        return true;
    }

    private static bool TryParseQuantity(string text, out decimal value)
    {
        value = 0m;

        return GermanQuantity().IsMatch(text.Trim())
               && DetectionParsers.TryParseGermanDecimal(text, out value);
    }

    private static bool TryParseMoneyCell(string text, bool signed, out decimal value)
    {
        bool isNegative = false;
        string amount = signed ? DetectionParsers.WithoutMinus(text, out isNegative) : text;
        bool success = TryParseMoneyCell(amount, MoneyCell(), out value);
        value = isNegative ? -value : value;

        return success;
    }

    private static bool TryParseMoneyCell(string text, Regex pattern, out decimal value)
    {
        Match match = pattern.Match(text.Trim());

        if (!match.Success)
        {
            value = 0m;
            return false;
        }

        return DetectionParsers.TryParseGermanDecimal(match.Groups["betrag"].Value, out value);
    }

    private static bool TryParseVatRate(string text, out decimal value)
    {
        Match match = VatCell().Match(text.Trim());

        if (!match.Success
            || !DetectionParsers.TryParseGermanDecimal(match.Groups["satz"].Value, out value))
        {
            value = 0m;
            return false;
        }

        return value is 7m or 19m;
    }

    private static string Cell(IReadOnlyDictionary<ColumnRole, string> cells, ColumnRole role)
        => cells.GetValueOrDefault(role, string.Empty);

    [GeneratedRegex(
        @"^[+]?(?:\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,4})?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex GermanQuantity();

    /// <summary>
    /// Menge und unmittelbar folgende Mengeneinheit, etwa <c>4,00 HUR</c>,
    /// <c>2,5 Stunden</c> oder <c>1,00 C62</c>. Die Einheit ist bewusst nur ein
    /// einzelnes Wort: Alles darüber hinaus ist Fließtext und keine Einheit.
    ///
    /// **Der Einheitenteil ist alphanumerisch, nicht rein alphabetisch.**
    /// UN/ECE-Codes tragen Ziffern – <c>C62</c> für Stück ist der häufigste
    /// überhaupt. Nur Buchstaben zuzulassen ließ <c>HUR</c> durch und
    /// <c>C62</c> auffliegen; weil eine nicht verstandene Zeile die ganze
    /// Tabelle verwirft, fiel damit eine vollständige Rechnung an einer
    /// einzigen Zeile.
    ///
    /// Dieses Muster entscheidet **nur über die Form**. Ob es die Einheit
    /// überhaupt gibt, entscheidet unverändert <see cref="PositionUnits.TryMapUnit"/> gegen
    /// die bekannten Schreibweisen und <see cref="UnitCodeList"/>. Ein
    /// alphanumerischer Token wird also bis zu dieser Allowlist durchgereicht
    /// und dort abgelehnt, wenn er nicht dazugehört – die Form wird
    /// durchlässiger, die fachliche Prüfung nicht.
    /// </summary>
    [GeneratedRegex(
        @"^(?<menge>[+]?(?:\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,4})?)\s+(?<einheit>[\p{L}\d²³]{1,12}\.?)$",
        RegexOptions.CultureInvariant)]
    private static partial Regex QuantityWithUnit();

    [GeneratedRegex(
        @"^(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2})(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MoneyCell();

    /// <summary>
    /// Ein Einzelpreis darf genauer sein als ein Cent. Vier Stellen nimmt auch
    /// das Formular an; mehr würde dort abgelehnt.
    /// </summary>
    [GeneratedRegex(
        @"^(?<betrag>(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2,4})(?:\s*(?:€|EUR))?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PriceCell();

    /// <summary>Ein Rabatt mit oder ohne Zeichen; leer oder ein Strich heißt keiner.</summary>
    [GeneratedRegex(
        @"^(?:[-–]|[-–]?\s*(?<wert>(?:\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{1,4})?)\s*(?<zeichen>%|€|EUR)?)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AllowanceCell();

    [GeneratedRegex(
        @"^(?<satz>7|19)(?:,0+)?\s*%?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex VatCell();

    [GeneratedRegex(@"\d,\d{2}(?!\d)|\d\s*(?:€|EUR)|€\s*\d", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AnyAmount();

    [GeneratedRegex(@"^(?:0(?:,0+)?\s*%?)?$", RegexOptions.CultureInvariant)]
    private static partial Regex EmptyOrZeroRate();
}
