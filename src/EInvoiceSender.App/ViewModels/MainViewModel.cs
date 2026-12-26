using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EInvoiceSender.App.Services;
using EInvoiceSender.Core.Batch;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Diagnostics;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Text;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Führt durch die fünf Schritte.
///
/// Dieses ViewModel bildet **keine** Fachlogik ab. Es kennt den aktuellen
/// Schritt, gibt den Weg vor und reicht das Ergebnis eines Schrittes an den
/// nächsten weiter. Gerechnet und geprüft wird ausschließlich in
/// <see cref="IEInvoiceService"/>.
///
/// **Regel für jedes await: <c>ConfigureAwait(true)</c>** – siehe
/// <see cref="StepViewModel"/>.
/// </summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsStore _settingsStore;
    private readonly InvoiceBatch _batch = new();
    private Invoice? _confirmedInvoice;
    private bool _hasPrefilled;

    /// <summary>
    /// Die PDF, mit der Schritt 2 zuletzt geöffnet wurde. Zu ihr gehören die
    /// Angaben im Formular.
    /// </summary>
    private string? _shownPdf;

    /// <summary>
    /// Hat der Anwender das Eingabeformular schon gesehen?
    ///
    /// Entscheidet, ob eine geänderte Firmenvorlage sofort greifen darf. Ab
    /// dem Augenblick, in dem Schritt 2 offen war, könnten dort eigene
    /// Eingaben stehen – die überschreibt nichts mehr ungefragt.
    /// </summary>
    private bool _formWasOpened;

    /// <summary>
    /// Die zuletzt eingelesene Firmenvorlage. Woran sonst sollte sich
    /// erkennen lassen, ob der Anwender in den Einstellungen wirklich etwas
    /// geändert hat?
    /// </summary>
    private CompanyTemplate? _appliedTemplate;

    public MainViewModel(
        PdfSelectionViewModel pdfSelection,
        InvoiceDataViewModel invoiceData,
        ReviewViewModel review,
        GenerationViewModel generation,
        ResultViewModel result,
        ISettingsStore settingsStore)
    {
        PdfSelection = pdfSelection;
        InvoiceData = invoiceData;
        Review = review;
        Generation = generation;
        Result = result;
        _settingsStore = settingsStore;

        PdfSelection.PropertyChanged += (_, _) =>
        {
            GoForwardCommand.NotifyCanExecuteChanged();
            NotifyBatchCommands();
        };
        _batch.Changed += (_, _) => ShowBatch();
        Review.PropertyChanged += (_, _) => GoForwardCommand.NotifyCanExecuteChanged();
        InvoiceData.CompanyTemplateSaved += OnCompanyTemplateSaved;
    }

    /// <summary>Schritt 1.</summary>
    public PdfSelectionViewModel PdfSelection { get; }

    /// <summary>Schritt 2.</summary>
    public InvoiceDataViewModel InvoiceData { get; }

    /// <summary>Schritt 3.</summary>
    public ReviewViewModel Review { get; }

    /// <summary>Schritt 4.</summary>
    public GenerationViewModel Generation { get; }

    /// <summary>Schritt 5.</summary>
    public ResultViewModel Result { get; }

    /// <summary>
    /// Der aktuell sichtbare Schritt.
    ///
    /// Beide Navigationsbefehle lesen ihn, also müssen auch beide
    /// benachrichtigt werden.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StepTitle))]
    [NotifyPropertyChangedFor(nameof(IsFinished))]
    [NotifyPropertyChangedFor(nameof(ShowsForwardButton))]
    [NotifyPropertyChangedFor(nameof(IsFinishedWithoutNext))]
    [NotifyPropertyChangedFor(nameof(OffersStartOverAside))]
    [NotifyPropertyChangedFor(nameof(OffersNextAtFinish))]
    [NotifyPropertyChangedFor(nameof(OffersNextAtStart))]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    [NotifyCanExecuteChangedFor(nameof(GoForwardCommand))]
    private WizardStep _currentStep = WizardStep.SelectPdf;

    /// <summary>Steht der Vorgang am Ende?</summary>
    public bool IsFinished => CurrentStep == WizardStep.Finish;

    /// <summary>
    /// Wird „Weiter“ überhaupt angezeigt?
    ///
    /// Im letzten Schritt nicht. Dort gibt es nichts mehr, wohin es führen
    /// könnte, und eine abgeblendete Schaltfläche sagt genau das nicht: Sie
    /// sieht aus, als fehle noch eine Angabe oder als halte eine Prüfung den
    /// Anwender auf. Das war der Befund aus dem manuellen Testlauf – der
    /// Vorgang war fertig, und das Fenster wirkte, als sei er es nicht.
    ///
    /// „Zurück“ bleibt dagegen stehen: Wer nach dem Erzeugen noch etwas
    /// ändern will, muss zurückgehen können.
    /// </summary>
    public bool ShowsForwardButton => !IsFinished;

    /// <summary>
    /// Ist „Neue Rechnung“ die naheliegende nächste Handlung? Warten in der
    /// Liste noch offene PDFs, ist es stattdessen „Nächste Rechnung“.
    /// </summary>
    public bool IsFinishedWithoutNext => IsFinished && !_batch.CanMoveOn;

    /// <summary>Steht „Neue Rechnung“ als Nebenhandlung da?</summary>
    public bool OffersStartOverAside => !IsFinishedWithoutNext;

    /// <summary>Führt Schritt 5 zur nächsten offenen PDF?</summary>
    public bool OffersNextAtFinish => IsFinished && _batch.CanMoveOn;

    /// <summary>
    /// Geht es schon in Schritt 1 weiter? Das ist der Fall, wenn die aktuelle
    /// PDF nicht geeignet ist. Sie hält die übrigen nicht auf.
    /// </summary>
    public bool OffersNextAtStart => CurrentStep == WizardStep.SelectPdf && _batch.CanMoveOn;

    /// <summary>Gibt es mehrere PDFs? Mit einer einzelnen bleibt die Liste ausgeblendet.</summary>
    public bool ShowsBatch => _batch.HasSeveral;

    /// <summary>Etwa „Rechnung 2 von 5“.</summary>
    public string BatchPosition => _batch.PositionText;

    /// <summary>Etwa „3 offen, 1 fertig“.</summary>
    public string BatchSummary => _batch.SummaryText;

    /// <summary>Die Zeilen der Liste.</summary>
    public IReadOnlyList<BatchRow> BatchRows => BatchRow.From(_batch);

    /// <summary>
    /// Fragt nach, ob die Liste mit so vielen offenen PDFs verworfen werden
    /// darf. Setzt das Fenster, denn ein Dialog braucht WPF.
    /// </summary>
    public Func<int, bool>? ConfirmDiscardingBatch { get; set; }

    /// <summary>
    /// Läuft gerade eine längere Arbeit?
    ///
    /// Alle Befehle unten lesen diesen Wert in ihrer Freigabeprüfung, also
    /// müssen auch alle benachrichtigt werden. Fehlt hier ein Eintrag, bleibt
    /// die zugehörige Schaltfläche im zuletzt bewerteten Zustand hängen –
    /// bewacht von <c>CommandEnablementTests</c>.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    [NotifyCanExecuteChangedFor(nameof(GoForwardCommand))]
    [NotifyCanExecuteChangedFor(nameof(StartOverCommand))]
    [NotifyCanExecuteChangedFor(nameof(SkipInvoiceCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextInvoiceCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenListedCommand))]
    private bool _isBusy;

    /// <summary>Statuszeile für den Anwender.</summary>
    [ObservableProperty]
    private string _statusMessage = "Wählen Sie die PDF-Rechnung aus, die Sie versenden möchten.";

    /// <summary>
    /// Eine unerwartete Störung, die nicht zu einem einzelnen Feld gehört.
    /// Leer, solange alles in Ordnung ist.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    /// <summary>Liegt eine Störung an?</summary>
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>Überschrift des aktuellen Schrittes.</summary>
    public string StepTitle => CurrentStep switch
    {
        WizardStep.SelectPdf => "Schritt 1 von 5: PDF-Rechnung auswählen",
        WizardStep.EnterData => "Schritt 2 von 5: Rechnungsdaten erfassen",
        WizardStep.Review => "Schritt 3 von 5: Angaben mit der PDF vergleichen",
        WizardStep.Generate => "Schritt 4 von 5: E-Rechnung erzeugen und prüfen",
        WizardStep.Finish => "Schritt 5 von 5: Speichern und versenden",
        _ => "E-Rechnung erstellen",
    };

    /// <summary>
    /// Der aktuelle Stand für das Fenster „Problem melden“. Was davon in den
    /// Text darf, entscheidet <see cref="ProblemReport"/>.
    /// </summary>
    public ProblemReportFacts DescribeState() => new()
    {
        ProgramVersion = ProgramVersion.Text,
        WindowsVersion = Environment.OSVersion.Version,
        Step = (int)CurrentStep,
        Format = InvoiceData.Draft.OutputFormat,
        Pdf = PdfSelection.Report,
        Detection = PdfSelection.Detection,
        MessageIds = new StepViewModel[] { PdfSelection, InvoiceData, Review, Generation, Result }
            .SelectMany(step => step.Findings)
            .Select(finding => finding.Finding.RuleId),
    };

    /// <summary>
    /// Lädt die gespeicherte Firmenvorlage und trägt sie in das Formular ein.
    ///
    /// Läuft beim Start und beim Beginn jeder weiteren Rechnung – jedes Mal
    /// frisch von der Festplatte. Nur so wirkt eine Änderung in den
    /// Einstellungen auf den nächsten Vorgang, ohne dass die Anwendung neu
    /// gestartet werden muss.
    ///
    /// Bewusst **nicht** mitten in einem laufenden Vorgang: Dort würde sie
    /// eingetippte Rechnungsdaten überschreiben.
    /// </summary>
    public async Task LoadTemplateAsync(CancellationToken cancellationToken = default)
    {
        if (await TryLoadTemplateAsync(cancellationToken).ConfigureAwait(true) is not { } template)
        {
            return;
        }

        InvoiceData.ApplyTemplate(template);
        Result.EmailSubject = template.DefaultEmailSubject ?? Result.EmailSubject;
        Result.EmailBody = template.DefaultEmailBody ?? Result.EmailBody;

        if (!string.IsNullOrWhiteSpace(template.LastOutputDirectory))
        {
            Review.OutputDirectory = template.LastOutputDirectory;
        }
    }

    /// <summary>
    /// Liest die gespeicherte Vorlage. Liefert <c>null</c>, wenn sie sich nicht
    /// lesen lässt – dann steht die Begründung in der Störungsanzeige.
    /// </summary>
    private async Task<CompanyTemplate?> TryLoadTemplateAsync(CancellationToken cancellationToken)
    {
        try
        {
            _appliedTemplate = await _settingsStore.LoadTemplateAsync(cancellationToken)
                .ConfigureAwait(true);

            return _appliedTemplate;
        }
        catch (IOException exception)
        {
            // Eine beschädigte Vorlage darf den Start nicht verhindern.
            ErrorMessage = "Die gespeicherte Firmenvorlage konnte nicht gelesen werden. "
                           + "Die Felder bleiben leer; über Einstellungen können Sie sie neu "
                           + $"erfassen. Technisch: {exception.Message}";

            return null;
        }
    }

    /// <summary>
    /// Übernimmt eine in den Einstellungen geänderte Firmenvorlage, sofern der
    /// Anwender noch keinen Vorgang begonnen hat.
    ///
    /// **Der Fall aus der Bedienung:** Anwendung läuft, Einstellungen öffnen,
    /// Firmenvorlage ändern, speichern, schließen. Ohne diesen Aufruf hätte
    /// die Anwendung neu gestartet werden müssen, damit die neuen Vorgaben
    /// ankommen.
    ///
    /// **Die Grenze:** War Schritt 2 schon offen, wird nichts ungefragt
    /// ausgetauscht – dort können längst eigene Rechnungsdaten stehen.
    /// Stattdessen legt das Formular die Frage vor, ob die neuen
    /// Verkäuferdaten schon für diese Rechnung gelten sollen. Wer verneint,
    /// bekommt sie ab der nächsten – siehe <see cref="StartOverAsync"/>.
    /// </summary>
    public async Task ApplyChangedTemplateAsync(CancellationToken cancellationToken = default)
    {
        if (!_formWasOpened)
        {
            InvoiceData.Reset();

            await LoadTemplateAsync(cancellationToken).ConfigureAwait(true);

            return;
        }

        // Ein dort gelöschter Käufer füllt auch die laufende Rechnung nicht mehr.
        await InvoiceData.BuyerMemory.LoadAsync(cancellationToken).ConfigureAwait(true);

        CompanyTemplate? template = await TryLoadTemplateAsync(cancellationToken).ConfigureAwait(true);

        if (template is not null && SellerDataChanged(template))
        {
            InvoiceData.AskAboutChangedTemplate(template);
        }
    }

    /// <summary>
    /// Unterscheidet sich die gespeicherte Vorlage in dem, was auf der Rechnung
    /// steht?
    ///
    /// Das zuletzt verwendete Ausgabeverzeichnis bleibt dabei außen vor: Es
    /// wird nach jeder erzeugten Rechnung mitgeschrieben und hat mit den
    /// Verkäuferdaten nichts zu tun. Ohne diese Ausnahme käme die Rückfrage,
    /// obwohl niemand etwas geändert hat.
    /// </summary>
    private bool SellerDataChanged(CompanyTemplate template)
        => _appliedTemplate is null
           || template with { LastOutputDirectory = null }
              != _appliedTemplate with { LastOutputDirectory = null };

    /// <summary>
    /// Synchronisiert nur den bekannten Speicherstand. Die laufende Rechnung
    /// wird nach dem ausdrücklichen Speichern weder verändert noch neu befüllt.
    /// </summary>
    private void OnCompanyTemplateSaved(CompanyTemplate template)
    {
        _appliedTemplate = template;
    }

    /// <summary>Geht einen Schritt zurück.</summary>
    [RelayCommand(CanExecute = nameof(CanGoBack))]
    public void GoBack()
    {
        if (CurrentStep > WizardStep.SelectPdf)
        {
            CurrentStep--;
        }
    }

    private bool CanGoBack() => CurrentStep > WizardStep.SelectPdf && !IsBusy;

    /// <summary>Geht einen Schritt vor, sofern der aktuelle abgeschlossen ist.</summary>
    [RelayCommand(CanExecute = nameof(CanGoForward))]
    public async Task GoForwardAsync(CancellationToken cancellationToken = default)
    {
        ErrorMessage = string.Empty;

        switch (CurrentStep)
        {
            case WizardStep.SelectPdf when PdfSelection.IsSuitable && !PdfSelection.IsChecking:
                bool replacesPdf = _shownPdf is not null && _shownPdf != PdfSelection.ContentId;

                if (replacesPdf)
                {
                    await BeginInvoiceAsync(cancellationToken).ConfigureAwait(true);
                }

                await PrefillFromDetectionAsync(cancellationToken).ConfigureAwait(true);
                await InvoiceData.BuyerMemory.LoadAsync(cancellationToken).ConfigureAwait(true);
                InvoiceData.LimitFormats(zugferdAvailable: !PdfSelection.XmlOnlyAccepted);

                if (replacesPdf)
                {
                    StatusMessage = "Sie haben eine andere PDF gewählt. Das Formular wurde dafür "
                        + "neu ausgefüllt; Eingaben zur vorigen PDF sind nicht mehr enthalten.";
                }

                CurrentStep = WizardStep.EnterData;
                _formWasOpened = true;

                if (_shownPdf != PdfSelection.ContentId)
                {
                    _shownPdf = PdfSelection.ContentId;
                    InvoiceData.ShowFromTop();
                }

                break;

            case WizardStep.EnterData:
                EnterReviewIfDataIsValid();
                break;

            case WizardStep.Review when Review.ContentMatchConfirmed:
                await GenerateAsync(cancellationToken).ConfigureAwait(true);
                break;

            default:
                break;
        }
    }

    private bool CanGoForward() => CurrentStep switch
    {
        WizardStep.SelectPdf => PdfSelection.IsSuitable && !PdfSelection.IsChecking && !IsBusy,
        WizardStep.EnterData => !IsBusy,
        WizardStep.Review => Review.ContentMatchConfirmed && !IsBusy,
        _ => false,
    };

    /// <summary>
    /// Übergibt das Erkennungsergebnis aus Schritt 1 an das Formular.
    ///
    /// Passiert genau einmal beim Übergang, nicht bei jedem Blättern – sonst
    /// würden von Hand geänderte Werte wieder überschrieben.
    /// </summary>
    private async Task PrefillFromDetectionAsync(CancellationToken cancellationToken)
    {
        StatusMessage = "Erfassen Sie die Rechnungsdaten so, wie sie in der PDF stehen.";

        if (_hasPrefilled || PdfSelection.Detection is not { HasUsableText: true } detection)
        {
            return;
        }

        // Wie viele Felder vorausgefüllt wurden, steht im Hinweis oben im
        // Formular. Die Statuszeile meldet den Stand des Arbeitsablaufs; sie
        // wiederholt denselben Satz nicht ein zweites Mal.

        _hasPrefilled = true;

        CompanyTemplate? template = null;

        try
        {
            template = await _settingsStore.LoadTemplateAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (IOException)
        {
            // Ohne Vorlage wird eben weniger vorausgefüllt.
        }

        InvoiceData.ApplyDetection(detection, template);
    }

    private void EnterReviewIfDataIsValid()
    {
        Invoice? invoice = InvoiceData.Validate(out string message);
        StatusMessage = message;

        if (invoice is null || InvoiceData.Totals is null)
        {
            return;
        }

        _confirmedInvoice = invoice;

        Review.Show(
            invoice,
            InvoiceData.Totals,
            PdfSelection.PreviewImage,
            InvoiceData.Draft.OutputFormat == EInvoiceFormat.Zugferd
                && PdfSelection.Report?.HasExistingInvoice == true,
            InvoiceData.Draft.OutputFormat);
        Review.ShowWarnings(InvoiceData.Findings);

        // Der aus der PDF gelesene Betrag ist keine rechtliche Wahrheit,
        // sondern ein zweites, unabhängiges Signal. Weicht er ab, sieht der
        // Anwender das genau dort, wo er ohnehin vergleichen soll.
        //
        // Eine zugeordnete Tabelle bringt ihre eigenen Summen mit, etwa die
        // unter einem Rabatt auf die ganze Rechnung.
        Review.ShowTotalsComparison((InvoiceData.TableDetection ?? PdfSelection.Detection) is { HasUsableText: true } detection
            ? TotalsCrossCheck.Compare(detection.Totals, InvoiceData.Totals)
            : TotalsComparison.NotPossible);

        CurrentStep = WizardStep.Review;
    }

    private async Task GenerateAsync(CancellationToken cancellationToken)
    {
        if (_confirmedInvoice is not { } invoice || PdfSelection.Report is not { } preflight)
        {
            return;
        }

        CurrentStep = WizardStep.Generate;
        IsBusy = true;

        try
        {
            var request = new CreateEInvoiceRequest(
                SourcePdfPath: preflight.FilePath,
                Invoice: invoice,
                ContentMatchConfirmed: Review.ContentMatchConfirmed,
                OutputDirectory: Review.OutputDirectory,
                ExistingInvoiceReplacementConfirmed: Review.ExistingInvoiceReplacementConfirmed,
                RasterFallbackConfirmed: PdfSelection.RasterFallbackConfirmed,
                Format: Review.Format);

            CreateEInvoiceResult result = await Generation.RunAsync(request).ConfigureAwait(true);

            if (result.Succeeded)
            {
                Result.Show(result, invoice);
                MarkCurrent(BatchPdfState.Done);
                CurrentStep = WizardStep.Finish;
                StatusMessage = "Die E-Rechnung wurde erzeugt und geprüft.";

                await RememberOutputDirectoryAsync(cancellationToken).ConfigureAwait(true);

                // Erst jetzt: Eine abgebrochene Rechnung hinterlässt nichts.
                string problem = await InvoiceData.BuyerMemory.SaveAsync(cancellationToken).ConfigureAwait(true);
                StatusMessage = $"{StatusMessage} {problem}".TrimEnd();
            }
            else
            {
                StatusMessage = result.Canceled
                    ? "Der Vorgang wurde abgebrochen. Es wurde keine Datei erzeugt."
                    : "Die E-Rechnung konnte nicht erzeugt werden. Die Liste nennt die Ursache.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RememberOutputDirectoryAsync(CancellationToken cancellationToken)
    {
        try
        {
            CompanyTemplate template = await _settingsStore.LoadTemplateAsync(cancellationToken)
                .ConfigureAwait(true);

            await _settingsStore
                .SaveTemplateAsync(template with { LastOutputDirectory = Review.OutputDirectory }, cancellationToken)
                .ConfigureAwait(true);
        }
        catch (IOException)
        {
            // Das Merken des Ordners ist eine Annehmlichkeit. Schlägt es fehl,
            // ist die erzeugte Rechnung davon unberührt.
        }
    }

    /// <summary>
    /// Beginnt eine neue Rechnung.
    ///
    /// **Alle fünf Schritte** werden zurückgesetzt – auch das Eingabeformular.
    /// Genau das fehlte: Rechnungsnummer, Käufer, Datumsangaben, Positionen
    /// und Summen der vorigen Rechnung standen danach noch im Formular, weil
    /// nur die übrigen vier Schritte zurückgesetzt wurden.
    ///
    /// Anschließend werden die dauerhaften Vorgaben des Anwenders wieder
    /// eingetragen: eigene Firma, Bankverbindung, Standardwährung,
    /// Zahlungsbedingungen, Ausgabeordner und E-Mail-Vorgaben. Sie kommen
    /// frisch aus der gespeicherten Vorlage, nicht aus dem alten Formular.
    ///
    /// Eine Liste mehrerer PDFs wird dabei verworfen. Sind darin noch welche
    /// offen, wird vorher gefragt.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStartOver))]
    public async Task StartOverAsync(CancellationToken cancellationToken = default)
    {
        if (_batch is { HasSeveral: true, OpenCount: > 0 }
            && ConfirmDiscardingBatch?.Invoke(_batch.OpenCount) == false)
        {
            return;
        }

        _batch.Clear();

        await LeaveInvoiceAsync(cancellationToken).ConfigureAwait(true);

        StatusMessage = "Wählen Sie die nächste PDF-Rechnung aus.";
    }

    /// <summary>
    /// Geht zurück in Schritt 1 und verwirft alles zur bisherigen Rechnung,
    /// auch die PDF und die Zustimmungen dazu. Gilt für „Neue Rechnung“ und
    /// für jeden Wechsel innerhalb der Liste.
    /// </summary>
    private async Task LeaveInvoiceAsync(CancellationToken cancellationToken)
    {
        PdfSelection.Reset();
        _shownPdf = null;
        _formWasOpened = false;

        CurrentStep = WizardStep.SelectPdf;
        ErrorMessage = string.Empty;

        await BeginInvoiceAsync(cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// Verwirft alles, was zur vorigen Rechnung gehört, und trägt die
    /// gespeicherten Vorgaben neu ein. Die gewählte PDF bleibt.
    /// </summary>
    private async Task BeginInvoiceAsync(CancellationToken cancellationToken)
    {
        InvoiceData.Reset();
        Review.Reset();
        Generation.Reset();
        Result.Reset();
        _confirmedInvoice = null;
        _hasPrefilled = false;

        await LoadTemplateAsync(cancellationToken).ConfigureAwait(true);
    }

    private bool CanStartOver() => !IsBusy;

    /// <summary>
    /// Nimmt ausgewählte oder hereingezogene Dateien an.
    ///
    /// Nur in Schritt 1 beginnen sie etwas Neues: eine einzelne PDF ersetzt die
    /// bisherige, mehrere bilden eine Liste. Danach werden sie angehängt, und
    /// die Rechnung in Arbeit bleibt unberührt. Sonst entstünde aus der neuen
    /// PDF eine E-Rechnung mit den bestätigten Angaben der alten.
    /// </summary>
    public async Task TakeFilesAsync(IEnumerable<string> paths, CancellationToken cancellationToken = default)
    {
        PdfDrop drop = PdfDrop.From(paths);

        if (drop.Pdfs.Count == 0)
        {
            StatusMessage = drop.LeftOutText;

            return;
        }

        bool startsAnew = CurrentStep == WizardStep.SelectPdf
            && !_batch.HasSeveral && !IsBusy && !PdfSelection.IsChecking;

        if (startsAnew && drop.Pdfs.Count == 1)
        {
            _batch.Start(drop.Pdfs);

            if (drop.LeftOutText.Length > 0)
            {
                StatusMessage = drop.LeftOutText;
            }

            await InspectCurrentAsync(cancellationToken).ConfigureAwait(true);

            return;
        }

        if (startsAnew)
        {
            _batch.Start(drop.Pdfs);

            await ShowCurrentAsync(cancellationToken).ConfigureAwait(true);
        }
        else
        {
            int added = _batch.Add(drop.Pdfs);
            StatusMessage = added switch
            {
                > 0 => $"{Plural.Count(added, "PDF", "PDFs")} zur Liste hinzugefügt. "
                    + "Die aktuelle Rechnung bleibt geöffnet.",
                _ when _batch.HasSeveral => "Das steht schon in der Liste.",
                _ => "Diese PDF ist schon geöffnet.",
            };
        }

        StatusMessage = $"{StatusMessage} {drop.LeftOutText}".TrimEnd();
    }

    /// <summary>Überspringt die aktuelle PDF und geht zur nächsten offenen.</summary>
    [RelayCommand(CanExecute = nameof(CanSkipInvoice))]
    public async Task SkipInvoiceAsync(CancellationToken cancellationToken = default)
    {
        MarkCurrent(BatchPdfState.Skipped);

        await NextInvoiceAsync(cancellationToken).ConfigureAwait(true);
    }

    private bool CanSkipInvoice() => _batch.CanSkip && !IsBusy && !PdfSelection.IsChecking;

    /// <summary>Geht zur nächsten offenen PDF der Liste.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToNextInvoice))]
    public async Task NextInvoiceAsync(CancellationToken cancellationToken = default)
    {
        if (_batch.FindNextOpen() is { } next)
        {
            _batch.Open(next);

            await ShowCurrentAsync(cancellationToken).ConfigureAwait(true);

            return;
        }

        _batch.LeaveCurrent();

        await LeaveInvoiceAsync(cancellationToken).ConfigureAwait(true);

        StatusMessage = "In der Liste ist keine Rechnung mehr offen. "
            + "Übersprungene können Sie dort noch einmal aufrufen.";
    }

    private bool CanGoToNextInvoice() => _batch.CanMoveOn && !IsBusy && !PdfSelection.IsChecking;

    /// <summary>Ruft eine bestimmte PDF der Liste auf, etwa eine übersprungene.</summary>
    [RelayCommand(CanExecute = nameof(CanOpenListed))]
    public async Task OpenListedAsync(BatchRow? row, CancellationToken cancellationToken = default)
    {
        if (row is null || !_batch.CanOpen(row.Pdf))
        {
            return;
        }

        _batch.Open(row.Pdf);

        await ShowCurrentAsync(cancellationToken).ConfigureAwait(true);
    }

    private bool CanOpenListed() => !IsBusy && !PdfSelection.IsChecking;

    /// <summary>
    /// Beginnt die aktuelle PDF der Liste von vorn. Eine Datei, die sich nicht
    /// prüfen lässt, hält die übrigen nicht auf.
    /// </summary>
    private async Task ShowCurrentAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;

        try
        {
            await LeaveInvoiceAsync(cancellationToken).ConfigureAwait(true);

            StatusMessage = $"{_batch.PositionText} ist geöffnet.";

            await InspectCurrentAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            MarkCurrent(BatchPdfState.Unsuitable);
            ErrorMessage = $"Die Datei konnte nicht geprüft werden. Technische Angabe: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task InspectCurrentAsync(CancellationToken cancellationToken)
    {
        if (_batch.Current is not { } pdf)
        {
            return;
        }

        await PdfSelection.InspectAsync(pdf.Path, cancellationToken).ConfigureAwait(true);

        if (PdfSelection.Report is { CanProceed: false, AllowsXmlOnly: false })
        {
            _batch.Mark(pdf, BatchPdfState.Unsuitable);
        }
    }

    private void MarkCurrent(BatchPdfState state)
    {
        if (_batch.Current is { } pdf)
        {
            _batch.Mark(pdf, state);
        }
    }

    private void ShowBatch()
    {
        OnPropertyChanged(nameof(ShowsBatch));
        OnPropertyChanged(nameof(BatchPosition));
        OnPropertyChanged(nameof(BatchSummary));
        OnPropertyChanged(nameof(BatchRows));
        OnPropertyChanged(nameof(IsFinishedWithoutNext));
        OnPropertyChanged(nameof(OffersStartOverAside));
        OnPropertyChanged(nameof(OffersNextAtFinish));
        OnPropertyChanged(nameof(OffersNextAtStart));
        NotifyBatchCommands();
    }

    private void NotifyBatchCommands()
    {
        SkipInvoiceCommand.NotifyCanExecuteChanged();
        NextInvoiceCommand.NotifyCanExecuteChanged();
        OpenListedCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Gibt Ereignisverbindungen und die Abbruchquelle der Erzeugung frei.</summary>
    public void Dispose()
    {
        InvoiceData.CompanyTemplateSaved -= OnCompanyTemplateSaved;
        Generation.Dispose();
    }
}
