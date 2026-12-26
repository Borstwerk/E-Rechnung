using System.Globalization;
using System.Text.RegularExpressions;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Text;

namespace EInvoiceSender.Core.Diagnostics;

/// <summary>Was die Anwendung beim Öffnen des Meldefensters weiß.</summary>
public sealed record ProblemReportFacts
{
    public string ProgramVersion { get; init; } = string.Empty;
    public Version WindowsVersion { get; init; } = new(0, 0);

    /// <summary>Der sichtbare Schritt, 1 bis 5.</summary>
    public int Step { get; init; } = 1;
    public EInvoiceFormat Format { get; init; }
    public PdfPreflightReport? Pdf { get; init; }
    public InvoiceDetectionResult? Detection { get; init; }
    public IEnumerable<string> MessageIds { get; init; } = [];
    public Exception? Error { get; init; }
}

/// <summary>
/// Der Text, den ein Anwender in eine Fehlermeldung einfügen kann.
///
/// Meldungen sind öffentlich. Der Text entsteht deshalb nur aus den hier
/// aufgezählten Angaben und wird nicht aus einem vollen Text herausgekürzt.
/// Werte aus der Rechnung, Namen, Beträge, Dateinamen und Pfade kommen nicht
/// vor. Was als Zeichenkette aus der Datei stammt, muss einer festen Form
/// entsprechen, sonst entfällt es.
/// </summary>
public static partial class ProblemReport
{
    private static readonly string[] Steps =
    [
        "PDF auswählen", "Rechnungsdaten erfassen", "Angaben vergleichen", "E-Rechnung erzeugen",
        "Speichern und versenden",
    ];

    public static string Create(ProblemReportFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        return string.Join(Environment.NewLine, Lines(facts));
    }

    /// <summary>Windows 11 meldet sich ebenfalls als Version 10. Erst die Buildnummer unterscheidet.</summary>
    public static string WindowsName(Version version)
    {
        ArgumentNullException.ThrowIfNull(version);

        return version switch
        {
            { Major: 10, Build: >= 22000 } => "11",
            { Major: 10 } => "10",
            _ => "andere",
        };
    }

    /// <summary>Kennung und Klartext eines Ablehnungsgrundes.</summary>
    public static string Describe(PositionRejection reason)
    {
        string text = reason switch
        {
            PositionRejection.NoHeader => "kein bekannter Tabellenkopf",
            PositionRejection.SeveralTables => "mehrere verschiedene Tabellenköpfe",
            PositionRejection.VatRateUnclear => "Steuersatz nicht eindeutig",
            PositionRejection.CarryMismatch => "Übertrag passt nicht zu den Positionen",
            PositionRejection.NumberingBroken => "Positionsnummern nicht fortlaufend",
            PositionRejection.LineNotUnderstood => "Zeile in der Tabelle nicht verstanden",
            PositionRejection.EndNotFound => "Ende der Tabelle nicht gefunden",
            PositionRejection.PositionsAfterEnd => "weitere Positionen nach dem Ende der Tabelle",
            PositionRejection.AllowanceMismatch => "Rabatt oder Zuschlag geht nicht auf",
            PositionRejection.TotalsMismatch => "Summen passen nicht zu den Positionen",
            PositionRejection.SeveralLayouts => "mehrere gemerkte Aufbauten passen",
            _ => "Grund unbekannt",
        };

        return string.Create(CultureInfo.InvariantCulture, $"T{(int)reason:00} ({text})");
    }

    private static IEnumerable<string> Lines(ProblemReportFacts facts)
    {
        yield return $"Programm: BorstWerk E-Rechnung {facts.ProgramVersion}";
        yield return string.Create(
            CultureInfo.InvariantCulture,
            $"Windows: {WindowsName(facts.WindowsVersion)} (Build {facts.WindowsVersion.Build})");
        yield return string.Create(
            CultureInfo.InvariantCulture,
            $"Schritt: {facts.Step} – {Steps.ElementAtOrDefault(facts.Step - 1) ?? "unbekannt"}");
        yield return $"Ausgabeformat: {(facts.Format == EInvoiceFormat.XRechnung ? "XRechnung" : "ZUGFeRD")}";
        yield return $"PDF: {(facts.Pdf is null ? "keine ausgewählt" : string.Join(", ", Kind(facts.Pdf, facts.Detection)))}";

        if (facts.Detection is { HasUsableText: true } detection)
        {
            foreach (string line in Fields(detection))
            {
                yield return line;
            }

            string positions = detection.Lines.Count > 0
                ? "Positionen: erkannt"
                : $"Positionen: Tabelle nicht übernommen, {Describe(detection.PositionRejection)}";

            // Nur ob, nie womit: Die Überschriften gehören dem Anwender.
            yield return detection.UsesRememberedLayout ? $"{positions}, mit gemerktem Aufbau" : positions;
        }

        string[] messages = [.. facts.MessageIds.Where(id => MessageId().IsMatch(id)).Distinct()];

        if (messages.Length > 0)
        {
            yield return $"Meldungen: {string.Join(", ", messages)}";
        }

        if (facts.Error is not null)
        {
            yield return $"Störung: {string.Join(" > ", ErrorTypes(facts.Error))}";
        }
    }

    private static IEnumerable<string> Kind(PdfPreflightReport pdf, InvoiceDetectionResult? detection)
    {
        yield return Plural.Count(pdf.PageCount, "Seite", "Seiten");

        if (detection is not null)
        {
            yield return detection.HasUsableText ? "mit lesbarem Text" : "ohne lesbaren Text";
        }

        yield return pdf.AllFontsEmbedded ? "Schriften eingebettet" : "Schriften nicht vollständig eingebettet";

        if (PdfVersion().IsMatch(pdf.PdfVersion))
        {
            yield return $"PDF {pdf.PdfVersion}";
        }

        if (pdf.DeclaredPdfALevel is { } level && PdfALevel().IsMatch(level))
        {
            yield return $"PDF/A-{level}";
        }

        if (pdf.IsEncrypted)
        {
            yield return "geschützt";
        }

        if (pdf.IsDamaged)
        {
            yield return "beschädigt";
        }

        if (pdf.HasDigitalSignature)
        {
            yield return "signiert";
        }

        if (pdf.HasExistingInvoice)
        {
            yield return "enthält schon eine E-Rechnung";
        }
    }

    /// <summary>Die Bezeichnungen der Felder, nie ihre Werte.</summary>
    private static IEnumerable<string> Fields(InvoiceDetectionResult detection)
    {
        ILookup<DetectionEntryKind, string> labels = DetectionOverview.Describe(detection)
            .Where(entry => entry.Label is not null)
            .ToLookup(entry => entry.Kind, entry => entry.Label!);

        foreach ((DetectionEntryKind kind, string heading) in new[]
                 {
                     (DetectionEntryKind.Found, "Erkannt"),
                     (DetectionEntryKind.Uncertain, "Unsicher erkannt"),
                     (DetectionEntryKind.Missing, "Nicht gefunden"),
                 })
        {
            if (labels[kind].Any())
            {
                yield return $"{heading}: {string.Join(", ", labels[kind].Distinct())}";
            }
        }
    }

    private static IEnumerable<string> ErrorTypes(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            yield return current.GetType().FullName ?? current.GetType().Name;
        }
    }

    [GeneratedRegex(@"^APP-[A-Z]{3}-\d{3}\z", RegexOptions.CultureInvariant)]
    private static partial Regex MessageId();

    [GeneratedRegex(@"^[0-9]\.[0-9]\z", RegexOptions.CultureInvariant)]
    private static partial Regex PdfVersion();

    [GeneratedRegex(@"^[1-4][A-Za-z]?\z", RegexOptions.CultureInvariant)]
    private static partial Regex PdfALevel();
}
