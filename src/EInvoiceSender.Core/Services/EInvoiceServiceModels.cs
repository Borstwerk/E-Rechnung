using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.Core.Services;

/// <summary>Die einzelnen Schritte des Erzeugungsablaufs, in ihrer Reihenfolge.</summary>
public enum PipelineStep
{
    /// <summary>Die Eingangs-PDF wird geprüft.</summary>
    Preflight,

    /// <summary>Die erfassten Rechnungsdaten werden geprüft.</summary>
    ValidateInvoiceData,

    /// <summary>Die Rechnungs-XML wird erzeugt.</summary>
    CreateXml,

    /// <summary>Die erzeugte XML wird gegengeprüft.</summary>
    VerifyXml,

    /// <summary>Die PDF/A-3-Datei mit eingebetteter XML wird erzeugt.</summary>
    ComposePdfA,

    /// <summary>Die fertige Datei wird erneut geöffnet und ausgelesen.</summary>
    ReopenAndExtract,

    /// <summary>Externe Validatoren prüfen die fertige Datei.</summary>
    ExternalValidation,

    /// <summary>Der Validierungsbericht wird erstellt.</summary>
    BuildReport,

    /// <summary>Das Ergebnis wird gespeichert.</summary>
    Save,
}

/// <summary>Zustand eines Schrittes.</summary>
public enum StepState
{
    /// <summary>Der Schritt läuft gerade.</summary>
    Running,

    /// <summary>Der Schritt wurde erfolgreich beendet.</summary>
    Succeeded,

    /// <summary>Der Schritt lief mit Warnungen durch.</summary>
    SucceededWithWarnings,

    /// <summary>Der Schritt ist fehlgeschlagen; der Ablauf endet.</summary>
    Failed,

    /// <summary>Der Schritt wurde übersprungen.</summary>
    Skipped,
}

/// <summary>
/// Fortschrittsmeldung für die Oberfläche.
/// </summary>
/// <param name="Step">Betroffener Schritt.</param>
/// <param name="State">Zustand.</param>
/// <param name="Index">Nummer des Schrittes, beginnend bei 1.</param>
/// <param name="TotalSteps">Gesamtzahl der Schritte.</param>
/// <param name="Description">Deutscher Text zur Anzeige.</param>
public sealed record PipelineProgress(
    PipelineStep Step,
    StepState State,
    int Index,
    int TotalSteps,
    string Description);

/// <summary>
/// Auftrag zur Erzeugung einer E-Rechnung.
/// </summary>
/// <param name="SourcePdfPath">Die vorhandene PDF-Rechnung. Wird nie verändert.</param>
/// <param name="Invoice">Die erfassten und bestätigten Rechnungsdaten.</param>
/// <param name="ContentMatchConfirmed">
/// Bestätigung des Benutzers, dass die strukturierten Daten mit der sichtbaren
/// PDF übereinstimmen. **Ohne diese Bestätigung wird nichts erzeugt** – die
/// Sperre sitzt im Anwendungsfall, nicht nur in der Oberfläche
/// (docs/ARCHITECTURE.md, Abschnitt "Der Ablauf").
/// </param>
/// <param name="OutputDirectory">Zielverzeichnis für die Ergebnisdateien.</param>
/// <param name="OutputFileName">
/// Gewünschter Dateiname. Leer bedeutet: aus Rechnungsnummer und Empfänger
/// bilden.
/// </param>
/// <param name="OverwriteBehavior">Verhalten bei bereits vorhandener Zieldatei.</param>
/// <param name="ExistingInvoiceReplacementConfirmed">
/// Bestätigung, dass eine bereits in der PDF enthaltene Rechnungs-XML ersetzt
/// werden darf. Ohne sie bricht der Ablauf ab, statt still zu ersetzen.
/// </param>
/// <param name="WriteReportFiles">
/// Sollen der maschinenlesbare und der menschenlesbare Bericht als Dateien
/// abgelegt werden?
/// </param>
/// <param name="RasterFallbackConfirmed">
/// Bestätigung, dass anstelle des Originals eine sichtbare Kopie aus
/// dargestellten Seiten verwendet werden darf.
///
/// **Die Vorgabe ist falsch, und sie muss falsch bleiben.** Der Rasterweg
/// kostet den durchsuchbaren Text; das ist eine Entscheidung des Benutzers und
/// keine, die die Anwendung ihm abnimmt. Ist der Weg nötig und die Bestätigung
/// nicht erteilt, bricht der Anwendungsfall ab – die Sperre sitzt im Kern und
/// nicht in der Oberfläche, damit sie sich nicht umgehen lässt.
///
/// Die Bestätigung gilt für diesen einen Vorgang. Sie wird nirgends als
/// Einstellung aufbewahrt.
/// </param>
/// <param name="Format">
/// Was entstehen soll. Bei einer XRechnung wird die PDF nur gelesen und nicht
/// eingebettet.
/// </param>
public sealed record CreateEInvoiceRequest(
    string SourcePdfPath,
    Invoice Invoice,
    bool ContentMatchConfirmed,
    string OutputDirectory,
    string? OutputFileName = null,
    OverwriteBehavior OverwriteBehavior = OverwriteBehavior.CreateNumberedCopy,
    bool ExistingInvoiceReplacementConfirmed = false,
    bool WriteReportFiles = true,
    bool RasterFallbackConfirmed = false,
    EInvoiceFormat Format = EInvoiceFormat.Zugferd);

/// <summary>
/// Angaben zu einem beteiligten Prüfwerkzeug, für den Bericht.
/// </summary>
/// <param name="Name">Name des Werkzeugs.</param>
/// <param name="Version">Ermittelte Version, sofern bekannt.</param>
/// <param name="WasExecuted">Wurde es tatsächlich ausgeführt?</param>
/// <param name="Note">Erläuterung, falls es nicht ausgeführt wurde.</param>
public sealed record ValidatorInfo(string Name, string? Version, bool WasExecuted, string? Note = null);

/// <summary>
/// Das Ergebnis eines Erzeugungslaufs.
/// </summary>
/// <param name="Succeeded">Wurde eine gültige Datei erzeugt und gespeichert?</param>
/// <param name="OutputFile">Die gespeicherte E-Rechnung, falls erfolgreich.</param>
/// <param name="ReportJsonFile">Der maschinenlesbare Bericht, falls geschrieben.</param>
/// <param name="ReportTextFile">Die menschenlesbare Zusammenfassung, falls geschrieben.</param>
/// <param name="Report">Alle Befunde des gesamten Laufs.</param>
/// <param name="CompletedSteps">Zustand je Schritt, für die Anzeige.</param>
/// <param name="CreatedAt">Erzeugungszeitpunkt.</param>
/// <param name="StandardDescription">Verwendeter Standard und Profil.</param>
/// <param name="ProfileId">Verwendete Profilkennung.</param>
/// <param name="Validators">Beteiligte Prüfwerkzeuge mit Version.</param>
/// <param name="Canceled">Wurde der Lauf vom Benutzer abgebrochen?</param>
/// <param name="Format">Das erzeugte Format.</param>
public sealed record CreateEInvoiceResult(
    bool Succeeded,
    StoredFile? OutputFile,
    StoredFile? ReportJsonFile,
    StoredFile? ReportTextFile,
    ValidationReport Report,
    IReadOnlyList<PipelineProgress> CompletedSteps,
    DateTimeOffset CreatedAt,
    string StandardDescription,
    string ProfileId,
    IReadOnlyList<ValidatorInfo> Validators,
    bool Canceled = false,
    EInvoiceFormat Format = EInvoiceFormat.Zugferd);

/// <summary>
/// Der zentrale Dienst des Kerns.
///
/// Die Oberfläche kennt nur diese eine Schnittstelle. Alles Weitere –
/// Eingangsprüfung, Regelwerk, XML-Erzeugung, PDF/A-Aufwertung, Berichte –
/// liegt dahinter und wird von <c>EInvoiceService</c> zusammengeführt.
///
/// Die drei Methoden entsprechen den drei Fragen, die die Oberfläche stellt:
/// Kann ich diese PDF verwenden? Sind die erfassten Daten in Ordnung? Und:
/// bitte erzeuge die E-Rechnung.
/// </summary>
public interface IEInvoiceService
{
    /// <summary>Prüft, ob eine PDF-Datei als Grundlage taugt.</summary>
    Task<PdfPreflightReport> AnalyzePdfAsync(
        string pdfPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Prüft die erfassten Rechnungsdaten gegen das Regelwerk EN 16931 und,
    /// falls gewählt, gegen die zusätzlichen Pflichtangaben der XRechnung.
    ///
    /// Läuft ohne Datei- und Prozesszugriff und ist deshalb während der
    /// Eingabe jederzeit aufrufbar.
    /// </summary>
    ValidationReport ValidateInvoice(Invoice invoice, EInvoiceFormat format = EInvoiceFormat.Zugferd);

    /// <summary>Erzeugt und prüft die E-Rechnung.</summary>
    Task<CreateEInvoiceResult> CreateAsync(
        CreateEInvoiceRequest request,
        IProgress<PipelineProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
