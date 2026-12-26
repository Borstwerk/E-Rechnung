using System.Collections.Frozen;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>Die Mengeneinheiten einer Positionstabelle und ihre Schreibweisen.</summary>
internal static class PositionUnits
{
    private static readonly FrozenDictionary<string, string> UnitMappings =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["c62"] = "C62",
            ["stk"] = "C62",
            ["stueck"] = "C62",
            ["stück"] = "C62",
            ["hur"] = "HUR",
            ["h"] = "HUR",
            ["std"] = "HUR",
            ["stunde"] = "HUR",
            ["stunden"] = "HUR",
            ["kgm"] = "KGM",
            ["kg"] = "KGM",
            ["kilogramm"] = "KGM",
            ["mtr"] = "MTR",
            ["m"] = "MTR",
            ["meter"] = "MTR",
            ["min"] = "MIN",
            ["minute"] = "MIN",
            ["minuten"] = "MIN",
            ["tag"] = "DAY",
            ["tage"] = "DAY",
            ["woche"] = "WEE",
            ["wochen"] = "WEE",
            ["monat"] = "MON",
            ["monate"] = "MON",
            ["km"] = "KMT",
            ["kilometer"] = "KMT",
            ["m2"] = "MTK",
            ["qm"] = "MTK",
            ["m3"] = "MTQ",
            ["cbm"] = "MTQ",
            ["l"] = "LTR",
            ["liter"] = "LTR",
            ["t"] = "TNE",
            ["tonne"] = "TNE",
            ["tonnen"] = "TNE",
            ["psch"] = "LS",
            ["pausch"] = "LS",
            ["pauschal"] = "LS",
            ["pauschale"] = "LS",
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public static bool TryMapUnit(string text, out string code)
    {
        string normalized = NormalizeUnit(text);

        if (UnitMappings.TryGetValue(normalized, out string? mapped)
            && mapped is not null
            && UnitCodeList.IsSupported(mapped))
        {
            code = mapped;
            return true;
        }

        code = string.Empty;
        return false;
    }

    /// <summary>
    /// Bringt eine Einheit auf die Schreibweise von <see cref="UnitMappings"/>.
    ///
    /// Entfernt wird nur ein Punkt am Ende. Jedes andere Zeichen bleibt stehen
    /// und führt damit zur Ablehnung: Weggelassen machte es aus „m²“ einmal
    /// „m“, also aus Quadratmetern Meter.
    /// </summary>
    private static string NormalizeUnit(string text)
    {
        string unit = text.Trim().ToLowerInvariant();

        if (unit.EndsWith('.'))
        {
            unit = unit[..^1];
        }

        return unit.Replace('²', '2').Replace('³', '3');
    }
}
