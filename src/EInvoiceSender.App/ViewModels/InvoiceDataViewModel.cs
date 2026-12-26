using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EInvoiceSender.Core.Calculation;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Settings;
using EInvoiceSender.Core.Text;
using EInvoiceSender.Core.Validation;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Schritt 2: Die strukturierten Rechnungsdaten erfassen.
///
/// Das ViewModel hält nur das Formular und die Auswahllisten. Gelesen,
/// gerechnet und geprüft wird im Kern: <see cref="InvoiceDraft"/> wandelt die
/// Eingaben in eine <see cref="Invoice"/>, <see cref="InvoiceCalculator"/>
/// rechnet, und <see cref="IEInvoiceService.ValidateInvoice"/> prüft gegen
/// EN 16931.
/// </summary>
public sealed partial class InvoiceDataViewModel : StepViewModel
{
    private readonly IEInvoiceService _service;
    private readonly ISettingsStore _settingsStore;
    private CompanyTemplateSavePlan? _pendingCompanyTemplateSave;
    private DetectedOwnCompanyProposal? _ownCompanyProposal;

    public InvoiceDataViewModel(IEInvoiceService service, ISettingsStore settingsStore)
    {
        _service = service;
        _settingsStore = settingsStore;
        BuyerMemory = new BuyerMemory(Draft, settingsStore);

        // Die Summen sollen von selbst stimmen. Eine Positionsänderung meldet
        // sich, sobald die Zelle bestätigt ist – nicht bei jedem Tastendruck.
        // Mehr Ereignisse braucht es dafür nicht.
        Draft.Lines.CollectionChanged += OnLinesChanged;
        Draft.AllowancesAndCharges.CollectionChanged += OnAllowancesAndChargesChanged;
        Draft.Prepayments.CollectionChanged += OnPrepaymentsChanged;
        Draft.PropertyChanged += OnDraftPropertyChanged;
    }

    /// <summary>
    /// Meldet eine ausdrücklich gespeicherte Vorlage an die Ablaufsteuerung.
    /// Der laufende Entwurf wird dabei nicht erneut mit der Vorlage befüllt.
    /// </summary>
    public event Action<CompanyTemplate>? CompanyTemplateSaved;

    /// <summary>
    /// Bittet die Ansicht, wieder am Anfang zu beginnen. Die Scrollstelle ist
    /// reine Anzeige; wann sie zurückspringt, entscheidet der Ablauf.
    /// </summary>
    public event Action? ShowFromTopRequested;

    /// <summary>Zeigt den Schritt von oben, etwa mit einer neuen PDF.</summary>
    public void ShowFromTop()
    {
        ShowFromTopRequested?.Invoke();
    }

    /// <summary>Das Eingabeformular.</summary>
    public InvoiceDraft Draft { get; } = new();

    /// <summary>Die gemerkten Angaben zum Käufer (ER-070-KAE-01).</summary>
    public BuyerMemory BuyerMemory { get; }

    /// <summary>
    /// Hält die Summen aktuell, wenn Positionen hinzukommen oder wegfallen,
    /// und hört auf jede vorhandene Position.
    /// </summary>
    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (InvoiceLineDraft line in e.OldItems?.OfType<InvoiceLineDraft>() ?? [])
        {
            line.PropertyChanged -= OnLineChanged;
        }

        // Beim Zurücksetzen meldet die Sammlung keine alten Einträge. Deshalb
        // wird für jede vorhandene Position neu angemeldet; ein doppeltes
        // Abmelden davor ist unschädlich und hier die einfachste Absicherung.
        foreach (InvoiceLineDraft line in Draft.Lines)
        {
            line.PropertyChanged -= OnLineChanged;
            line.PropertyChanged += OnLineChanged;
        }

        UpdateExemptionReasons();
        RecalculateTotals();
    }

    /// <summary>
    /// Eine bestätigte Änderung an einer Position. Die Nummer zählt nicht: Sie
    /// wird beim Neunummerieren gesetzt und ändert an den Summen nichts.
    /// </summary>
    private void OnLineChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InvoiceLineDraft.Number))
        {
            return;
        }

        UpdateExemptionReasons();
        RecalculateTotals();
    }

    /// <summary>Dasselbe für Rabatt und Zuschläge auf die ganze Rechnung.</summary>
    private void OnAllowancesAndChargesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (AllowanceChargeDraft item in e.OldItems?.OfType<AllowanceChargeDraft>() ?? [])
        {
            item.PropertyChanged -= OnAllowanceChargeChanged;
        }

        foreach (AllowanceChargeDraft item in Draft.AllowancesAndCharges)
        {
            item.PropertyChanged -= OnAllowanceChargeChanged;
            item.PropertyChanged += OnAllowanceChargeChanged;
        }

        OnPropertyChanged(nameof(HasAllowancesAndCharges));
        UpdateExemptionReasons();
        RecalculateTotals();
    }

    private void OnAllowanceChargeChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateExemptionReasons();
        RecalculateTotals();
    }

    /// <summary>Dasselbe für die Anzahlungen.</summary>
    private void OnPrepaymentsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (PrepaymentDraft item in e.OldItems?.OfType<PrepaymentDraft>() ?? [])
        {
            item.PropertyChanged -= OnPrepaymentChanged;
        }

        foreach (PrepaymentDraft item in Draft.Prepayments)
        {
            item.PropertyChanged -= OnPrepaymentChanged;
            item.PropertyChanged += OnPrepaymentChanged;
        }

        OnPropertyChanged(nameof(HasPrepayments));
        UpdatePrepaymentText();
        RecalculateTotals();
    }

    private void OnPrepaymentChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdatePrepaymentText();
        RecalculateTotals();
    }

    private void UpdatePrepaymentText()
    {
        OnPropertyChanged(nameof(PrepaymentText));
        OnPropertyChanged(nameof(HasPrepaymentText));
    }

    /// <summary>Setzt diese Rechnung Anzahlungen ab?</summary>
    public bool HasPrepayments => Draft.Prepayments.Count > 0;

    /// <summary>Der Text zu den Anzahlungen, wie er in der E-Rechnung stehen wird.</summary>
    public string PrepaymentText => Draft.PrepaymentText;

    /// <summary>Sind die Angaben vollständig genug für den Text?</summary>
    public bool HasPrepaymentText => PrepaymentText.Length > 0;

    /// <summary>Gibt es Rabatt oder Zuschläge auf die ganze Rechnung?</summary>
    public bool HasAllowancesAndCharges => Draft.AllowancesAndCharges.Count > 0;

    /// <summary>
    /// Hält die Begründungsfelder passend zu den verwendeten
    /// Steuerkategorien.
    /// </summary>
    private void UpdateExemptionReasons()
    {
        Draft.UpdateExemptionReasons();
        OnPropertyChanged(nameof(HasExemptionReasons));
        OnPropertyChanged(nameof(AsksForDeliveryCountry));
        OnPropertyChanged(nameof(AsksForDeliveryPlace));
    }

    /// <summary>Nur eine innergemeinschaftliche Lieferung braucht das Lieferland.</summary>
    public bool AsksForDeliveryCountry => Draft.HasIntraCommunitySupply;

    /// <summary>Postleitzahl und Ort verlangt dabei nur die XRechnung.</summary>
    public bool AsksForDeliveryPlace => AsksForDeliveryCountry && IsXRechnung;

    /// <summary>Braucht mindestens eine Angabe eine Begründung der Steuerbefreiung?</summary>
    public bool HasExemptionReasons => Draft.ExemptionReasons.Count > 0;

    private void OnDraftPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InvoiceDraft.OutputFormat))
        {
            // Die Befunde gehören zur Prüfung des vorigen Formats.
            ClearFindings();
            OnPropertyChanged(nameof(IsZugferd));
            OnPropertyChanged(nameof(IsXRechnung));
            OnPropertyChanged(nameof(AsksForDeliveryPlace));
            OnPropertyChanged(nameof(OutputFormatHint));
            OnPropertyChanged(nameof(BuyerReferenceLabel));
            OnPropertyChanged(nameof(SuggestsXRechnung));
        }

        if (e.PropertyName == nameof(InvoiceDraft.Kind))
        {
            // Die Befunde gehören zur Prüfung der vorigen Art.
            ClearFindings();
            OnPropertyChanged(nameof(ShowsPrecedingInvoice));
            OnPropertyChanged(nameof(PrecedingInvoiceNumberLabel));
            OnPropertyChanged(nameof(KindHint));
            OnPropertyChanged(nameof(AsksForAdditionalPayment));
        }

        if (e.PropertyName == nameof(InvoiceDraft.BuyerCountry))
        {
            OnPropertyChanged(nameof(IsBuyerCountryEmpty));
        }

        if (e.PropertyName == nameof(InvoiceDraft.Currency))
        {
            UpdatePrepaymentText();
        }

        if (e.PropertyName == nameof(InvoiceDraft.BuyerReference))
        {
            OnPropertyChanged(nameof(SuggestsXRechnung));
        }

        if (e.PropertyName != nameof(InvoiceDraft.Origins))
        {
            return;
        }

        OnPropertyChanged(nameof(ShowsCompanyTemplateSaveOffer));
        SaveOwnCompanyDataCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Fehlt das Land des Käufers noch? Dann gibt es den Knopf „Deutschland“.</summary>
    public bool IsBuyerCountryEmpty => string.IsNullOrWhiteSpace(Draft.BuyerCountry);

    /// <summary>
    /// Trägt Deutschland als Land des Käufers ein. Nur auf Knopfdruck: Von
    /// selbst wird das Land nie ergänzt (DEC-008).
    /// </summary>
    [RelayCommand]
    public void SetBuyerCountryToGermany() => Draft.BuyerCountry = "DE";

    /// <summary>Gehört zu dieser Art eine ursprüngliche Rechnung?</summary>
    public bool ShowsPrecedingInvoice => Draft.Kind != InvoiceKind.Invoice;

    /// <summary>Bei der Gutschrift ist die Nummer freiwillig.</summary>
    public string PrecedingInvoiceNumberLabel => Draft.Kind == InvoiceKind.CreditNote
        ? "Nummer der alten Rechnung (wenn vorhanden)"
        : "Nummer der alten Rechnung";

    /// <summary>Was die gewählte Art für die Beträge bedeutet.</summary>
    public string KindHint => Draft.Kind switch
    {
        null => "Bitte wählen Sie die Art. Aus der PDF geht nicht eindeutig hervor, "
                + "ob der Kunde zahlt oder Geld zurückbekommt.",
        InvoiceKind.Cancellation => "Nimmt eine Rechnung ganz oder teilweise zurück. Mengen mit Minus "
                                    + "bedeuten: Der Kunde bekommt Geld zurück. Der Preis bleibt ohne Minus.",
        InvoiceKind.Replacement => "Tritt an die Stelle der alten Rechnung und nennt den neuen vollen Betrag.",
        InvoiceKind.CreditNote => "Der Kunde bekommt Geld zurück. Tragen Sie die Beträge ohne Minus ein. "
                                  + "Nicht gemeint ist eine Abrechnung, die Ihr Kunde für Sie ausstellt.",
        _ => "Auch für Abschlags- und Schlussrechnungen.",
    };

    /// <summary>
    /// Eine Korrektur mit positiven Beträgen fordert Geld nach. Das ist
    /// selten gemeint und wird deshalb bestätigt.
    /// </summary>
    public bool AsksForAdditionalPayment
        => Draft.Kind == InvoiceKind.Cancellation && Totals?.GrandTotal > 0m;

    /// <summary>Soll eine ZUGFeRD-PDF entstehen?</summary>
    public bool IsZugferd
    {
        get => Draft.OutputFormat == EInvoiceFormat.Zugferd;
        set
        {
            if (value)
            {
                Draft.OutputFormat = EInvoiceFormat.Zugferd;
            }
        }
    }

    /// <summary>Soll eine XRechnung entstehen?</summary>
    public bool IsXRechnung
    {
        get => Draft.OutputFormat == EInvoiceFormat.XRechnung;
        set
        {
            if (value)
            {
                Draft.OutputFormat = EInvoiceFormat.XRechnung;
            }
        }
    }

    /// <summary>Lässt sich die gewählte PDF als ZUGFeRD-Rechnung verwenden?</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OutputFormatHint))]
    private bool _zugferdAvailable = true;

    /// <summary>
    /// Wofür das gewählte Format gedacht ist. Welches der Empfänger verlangt,
    /// entscheidet die Anwendung nicht.
    /// </summary>
    public string OutputFormatHint => IsZugferd
        ? "Ihre PDF mit eingebetteten Rechnungsdaten. Das passt für die meisten Empfänger."
        : "Eine reine XML-Datei ohne sichtbare Rechnung, wie viele Behörden sie verlangen. "
          + "Welches Format gilt, sagt Ihnen Ihr Auftraggeber."
          + (ZugferdAvailable ? string.Empty : " ZUGFeRD ist mit der gewählten PDF nicht möglich.");

    /// <summary>
    /// Spricht eine gültige Leitweg-ID für eine XRechnung? Das ist nur ein
    /// Hinweis; umgeschaltet wird nie von selbst.
    /// </summary>
    public bool SuggestsXRechnung => IsZugferd && LeitwegId.IsValid(Draft.BuyerReference);

    /// <summary>Übernimmt aus Schritt 1, welche Formate die PDF zulässt.</summary>
    public void LimitFormats(bool zugferdAvailable)
    {
        ZugferdAvailable = zugferdAvailable;

        if (!zugferdAvailable)
        {
            Draft.OutputFormat = EInvoiceFormat.XRechnung;
        }
    }

    /// <summary>
    /// Beschriftung der Käuferreferenz (BT-10). Behörden erwarten dort ihre
    /// Leitweg-ID, und in einer XRechnung ist die Angabe Pflicht.
    /// </summary>
    public string BuyerReferenceLabel => Draft.OutputFormat == EInvoiceFormat.XRechnung
        ? "Leitweg-ID oder Referenz"
        : "Kundenreferenz (freiwillig)";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AsksForAdditionalPayment))]
    private InvoiceTotals? _totals;

    /// <summary>
    /// Was die Vorbefüllung aus der PDF übernommen hat. Leer, solange nichts
    /// erkannt wurde.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrefillMessage))]
    [NotifyPropertyChangedFor(nameof(HasPrefillMessage))]
    private PrefillSummary? _prefill;

    /// <summary>
    /// Ein Satz darüber, was vorausgefüllt wurde.
    ///
    /// Formuliert wird er im Kern (<see cref="PrefillNotice"/>) und nicht
    /// hier: Was gemeldet wird, ist eine fachliche Frage und damit ohne WPF
    /// prüfbar. Hier bleibt nur die Anzeige.
    /// </summary>
    public string PrefillMessage => PrefillNotice.Describe(Prefill);

    /// <summary>Gibt es einen Hinweis zur Vorbefüllung?</summary>
    public bool HasPrefillMessage => PrefillMessage.Length > 0;

    /// <summary>
    /// Wird bei manuellen Unternehmensfeldern oder einem konkreten,
    /// konservativ erkannten Seller-Proposal angeboten. Beliebige andere
    /// PDF-Erkennung reicht weiterhin nie aus.
    /// </summary>
    public bool ShowsCompanyTemplateSaveOffer
        => CompanyTemplateSavePlanner.HasManualInput(Draft) || HasOwnCompanyProposal;

    /// <summary>Ist für den aktuellen Entwurf ein bestätigbarer Seller vorhanden?</summary>
    public bool HasOwnCompanyProposal => _ownCompanyProposal is not null;

    /// <summary>Datensparsame Erklärung der jeweils angebotenen Speicheraktion.</summary>
    public string CompanyTemplateSaveOfferText => HasOwnCompanyProposal
        ? "Der Rechnungsaussteller wurde aus der PDF erkannt. Speichern Sie ihn nur, wenn dies Ihr eigenes Unternehmen ist. Es werden ausschließlich die hier vorgeschlagenen, unveränderten Verkäufer- und Bankangaben übernommen."
        : "Speichern Sie Ihre von Hand eingegebenen Verkäufer- und Bankangaben lokal als Vorlage für neue Rechnungen. Erkannte PDF-Daten ohne konkretes Seller-Angebot werden nicht übernommen.";

    /// <summary>Status der ausdrücklichen Vorlagenspeicherung.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCompanyTemplateSaveMessage))]
    private string _companyTemplateSaveMessage = string.Empty;

    /// <summary>Gibt es eine Status- oder Validierungsmeldung?</summary>
    public bool HasCompanyTemplateSaveMessage => CompanyTemplateSaveMessage.Length > 0;

    /// <summary>Wartet eine vorhandene Firmenvorlage auf Bestätigung?</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveOwnCompanyDataCommand))]
    private bool _hasCompanyTemplateOverwriteQuestion;

    /// <summary>
    /// Übernimmt ein Erkennungsergebnis in das Formular.
    ///
    /// Die Vertrauensstufen entscheiden dabei, was übernommen wird – siehe
    /// <see cref="DraftPrefiller"/>. Nichts davon geht ungeprüft weiter: Der
    /// Weg führt immer über die Bestätigung in Schritt 3.
    /// </summary>
    public void ApplyDetection(InvoiceDetectionResult detection, CompanyTemplate? ownCompany)
    {
        ArgumentNullException.ThrowIfNull(detection);

        if (!detection.HasUsableText)
        {
            return;
        }

        Prefill = DraftPrefiller.Apply(Draft, detection, ownCompany);
        TableDetection = detection.CanAssignColumns ? detection : null;
        TableMessage = TableAssignment.Describe(detection);
        SetOwnCompanyProposal(detection.OwnCompanyProposal);
        BuyerMemory.Refresh();
        RecalculateTotals();
    }

    /// <summary>
    /// Das Ergebnis, dessen Tabelle sich von Hand zuordnen lässt. Leer, wenn
    /// die eingebaute Erkennung den Tabellenkopf kennt.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OffersTableAssignment))]
    private InvoiceDetectionResult? _tableDetection;

    /// <summary>Was mit der Tabelle ist, neben dem Knopf „Spalten zuordnen“.</summary>
    [ObservableProperty]
    private string _tableMessage = string.Empty;

    /// <summary>Gibt es eine Tabelle, deren Spalten sich zuordnen lassen (ER-060-TAB-01)?</summary>
    public bool OffersTableAssignment => TableDetection is not null;

    /// <summary>
    /// Übernimmt die Positionen aus dem Fenster „Spalten zuordnen“. Dort ist
    /// auch schon gefragt, ob vorhandene Positionen ersetzt werden sollen.
    /// </summary>
    public void TakeTable(TableReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);

        PrefillSummary summary = DraftPrefiller.ReplaceLines(Draft, reading);

        if (summary.FilledLines == 0)
        {
            return;
        }

        SelectedLine = null;
        TableDetection = reading.Detection;
        TableMessage = PrefillNotice.Describe(summary);
        RecalculateTotals();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveLineCommand))]
    private InvoiceLineDraft? _selectedLine;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveAllowanceChargeCommand))]
    private AllowanceChargeDraft? _selectedAllowanceCharge;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemovePrepaymentCommand))]
    private PrepaymentDraft? _selectedPrepayment;

    /// <summary>Auswahlliste der Währungen.</summary>
    public static IReadOnlyList<CodeChoice> Currencies { get; } =
        [.. CurrencyCodeList.All.Select(e => new CodeChoice(e.Code, e.Name))];

    /// <summary>Auswahlliste der Länder.</summary>
    public static IReadOnlyList<CodeChoice> Countries { get; } =
        [.. CountryCodeList.All.Select(e => new CodeChoice(e.Code, e.Name))];

    /// <summary>Auswahlliste der gebräuchlichen Mengeneinheiten.</summary>
    public static IReadOnlyList<CodeChoice> Units { get; } =
        [.. UnitCodeList.CommonUnits.Select(e => new CodeChoice(e.Code, e.Name))];

    /// <summary>
    /// Auswahlliste der Steuerkategorien. Welche es gibt, legt der Kern fest.
    /// </summary>
    public static IReadOnlyList<VatCategoryChoice> VatCategories { get; } =
        [.. CodeValues.SelectableVatCategories.Select(c => new VatCategoryChoice(c, c.ToDisplayText()))];

    /// <summary>Auswahlliste: Art der Rechnung.</summary>
    public static IReadOnlyList<InvoiceKindChoice> InvoiceKinds { get; } =
        [.. Enum.GetValues<InvoiceKind>().Select(k => new InvoiceKindChoice(k, k.ToDisplayText()))];

    /// <summary>Auswahlliste: Rabatt oder Zuschlag.</summary>
    public static IReadOnlyList<AllowanceChargeKind> AllowanceChargeKinds { get; } =
        [new(IsCharge: false, "Rabatt"), new(IsCharge: true, "Zuschlag")];

    /// <summary>Fügt eine Position hinzu.</summary>
    [RelayCommand]
    public void AddLine()
    {
        SelectedLine = Draft.AddLine();
        RecalculateTotals();
    }

    /// <summary>Entfernt die gewählte Position.</summary>
    [RelayCommand(CanExecute = nameof(CanRemoveLine))]
    public void RemoveLine()
    {
        if (SelectedLine is null)
        {
            return;
        }

        Draft.Lines.Remove(SelectedLine);
        SelectedLine = Draft.Lines.Count > 0 ? Draft.Lines[^1] : null;
        Draft.RenumberLines();
        RecalculateTotals();
    }

    private bool CanRemoveLine() => SelectedLine is not null;

    /// <summary>Fügt einen Rabatt auf die ganze Rechnung hinzu.</summary>
    [RelayCommand]
    public void AddAllowance() => SelectedAllowanceCharge = Draft.AddAllowanceCharge(isCharge: false);

    /// <summary>Fügt einen Zuschlag auf die ganze Rechnung hinzu, etwa Versandkosten.</summary>
    [RelayCommand]
    public void AddCharge() => SelectedAllowanceCharge = Draft.AddAllowanceCharge(isCharge: true);

    /// <summary>Entfernt den gewählten Rabatt oder Zuschlag.</summary>
    [RelayCommand(CanExecute = nameof(CanRemoveAllowanceCharge))]
    public void RemoveAllowanceCharge()
    {
        if (SelectedAllowanceCharge is null)
        {
            return;
        }

        Draft.AllowancesAndCharges.Remove(SelectedAllowanceCharge);
        SelectedAllowanceCharge = Draft.AllowancesAndCharges.LastOrDefault();
    }

    private bool CanRemoveAllowanceCharge() => SelectedAllowanceCharge is not null;

    /// <summary>Fügt eine erhaltene Anzahlung hinzu.</summary>
    [RelayCommand]
    public void AddPrepayment() => SelectedPrepayment = Draft.AddPrepayment();

    /// <summary>Entfernt die gewählte Anzahlung.</summary>
    [RelayCommand(CanExecute = nameof(CanRemovePrepayment))]
    public void RemovePrepayment()
    {
        if (SelectedPrepayment is null)
        {
            return;
        }

        Draft.Prepayments.Remove(SelectedPrepayment);
        SelectedPrepayment = Draft.Prepayments.LastOrDefault();
    }

    private bool CanRemovePrepayment() => SelectedPrepayment is not null;

    /// <summary>
    /// Berechnet die Summen aus dem aktuellen Formularstand neu.
    ///
    /// Gerechnet wird **nur** über die Positionen. Vorher lief das über den Bau
    /// einer vollständigen Rechnung, und die Anzeige blieb leer, solange
    /// irgendeine andere Angabe fehlte – Rechnungsnummer, Käufer, Land. Der
    /// Anwender trug drei Positionen ein, drückte „Summen neu berechnen“ und
    /// sah nichts. Erst „Weiter“ brachte die Zahlen zum Vorschein, weil dort
    /// eine vollständige Rechnung entstand.
    ///
    /// Beanstandet wird hier nichts: Rechnen und Prüfen sind getrennt.
    /// </summary>
    [RelayCommand]
    public void RecalculateTotals() => Totals = Draft.TryCalculateTotals();

    /// <summary>
    /// Prüft die erfassten Daten und zeigt die Befunde an. Liefert die
    /// gebaute Rechnung, wenn keine Fehler vorliegen, sonst <c>null</c>.
    /// </summary>
    public Invoice? Validate(out string statusMessage)
    {
        ValidationReport buildReport = Draft.TryBuildInvoice(out Invoice? invoice);

        if (buildReport.HasErrors || invoice is null)
        {
            ShowFindings(buildReport);
            statusMessage = "Einige Eingaben konnten nicht gelesen werden.";

            return null;
        }

        Totals = InvoiceCalculator.Calculate(invoice);

        ValidationReport ruleReport = _service.ValidateInvoice(invoice, Draft.OutputFormat);
        ShowFindings(buildReport.Concat(ruleReport));

        statusMessage = ruleReport.HasErrors
            ? $"{Plural.Count(ruleReport.ErrorCount, "Angabe", "Angaben")} "
              + $"{Plural.Word(ruleReport.ErrorCount, "muss", "müssen")} noch korrigiert werden."
            : "Die Angaben sind vollständig und in sich stimmig.";

        return ruleReport.HasErrors ? null : invoice;
    }

    /// <summary>
    /// Setzt den Schritt auf den Anfangszustand zurück.
    ///
    /// Aufgerufen beim Beginn einer neuen Rechnung. Danach steht hier nichts
    /// mehr aus dem vorigen Vorgang: kein Formularinhalt, keine Positionen,
    /// keine Summen, keine Befunde, keine ausgewählte Zeile und kein Hinweis
    /// auf eine Vorbefüllung.
    /// </summary>
    public void Reset()
    {
        Draft.Reset();
        BuyerMemory.Reset();
        ZugferdAvailable = true;
        Prefill = null;
        TableDetection = null;
        TableMessage = string.Empty;
        SelectedLine = null;
        SelectedAllowanceCharge = null;
        SelectedPrepayment = null;
        Totals = null;
        ChangedTemplate = null;
        _pendingCompanyTemplateSave = null;
        SetOwnCompanyProposal(null);
        HasCompanyTemplateOverwriteQuestion = false;
        CompanyTemplateSaveMessage = string.Empty;
        ClearFindings();
    }

    /// <summary>
    /// Plant die Speicherung aus einer unmittelbar zuvor frisch geladenen
    /// Vorlage. Ohne diesen ausdrücklichen Befehl findet kein Schreibzugriff statt.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSaveOwnCompanyData))]
    public async Task SaveOwnCompanyDataAsync(CancellationToken cancellationToken = default)
    {
        ClearPendingCompanyTemplateSave();

        try
        {
            CompanyTemplate existing = await _settingsStore.LoadTemplateAsync(cancellationToken)
                .ConfigureAwait(true);
            CompanyTemplateSavePlan plan = CompanyTemplateSavePlanner.Plan(
                Draft, existing, _ownCompanyProposal);

            if (!plan.HasApprovedInput)
            {
                CompanyTemplateSaveMessage = plan.Errors[0];
                return;
            }

            if (!plan.IsChanged)
            {
                CompanyTemplateSaveMessage = "Diese Unternehmensdaten sind bereits gespeichert.";
                return;
            }

            if (plan.Errors.Count > 0)
            {
                CompanyTemplateSaveMessage = string.Join(" ", plan.Errors);
                return;
            }

            if (plan.RequiresConfirmation)
            {
                _pendingCompanyTemplateSave = plan;
                HasCompanyTemplateOverwriteQuestion = true;
                CompanyTemplateSaveMessage = string.Empty;
                return;
            }

            await PersistCompanyTemplateAsync(plan, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            CompanyTemplateSaveMessage =
                "Die Unternehmensdaten konnten nicht lokal gespeichert werden.";
        }
    }

    private bool CanSaveOwnCompanyData()
        => ShowsCompanyTemplateSaveOffer && !HasCompanyTemplateOverwriteQuestion;

    /// <summary>
    /// Bestätigt die Änderung einer vorhandenen Vorlage. Vor dem Schreiben wird
    /// erneut frisch gelesen; eine zwischenzeitliche Änderung bricht sicher ab.
    /// </summary>
    [RelayCommand]
    public async Task ConfirmCompanyTemplateOverwriteAsync(
        CancellationToken cancellationToken = default)
    {
        if (_pendingCompanyTemplateSave is not { } pending)
        {
            return;
        }

        try
        {
            CompanyTemplate current = await _settingsStore.LoadTemplateAsync(cancellationToken)
                .ConfigureAwait(true);

            if (current != pending.Existing)
            {
                ClearPendingCompanyTemplateSave();
                CompanyTemplateSaveMessage = "Die gespeicherte Vorlage wurde zwischenzeitlich geändert. "
                                             + "Bitte prüfen und speichern Sie erneut.";
                return;
            }

            CompanyTemplateSavePlan freshPlan = CompanyTemplateSavePlanner.Plan(
                Draft, current, _ownCompanyProposal);

            if (!freshPlan.CanSave)
            {
                ClearPendingCompanyTemplateSave();
                CompanyTemplateSaveMessage = freshPlan.IsChanged
                    ? string.Join(" ", freshPlan.Errors)
                    : "Diese Unternehmensdaten sind bereits gespeichert.";
                return;
            }

            await PersistCompanyTemplateAsync(freshPlan, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ClearPendingCompanyTemplateSave();
            CompanyTemplateSaveMessage =
                "Die Unternehmensdaten konnten nicht lokal gespeichert werden.";
        }
    }

    /// <summary>Verwirft die ausstehende Bestätigung ohne Schreibzugriff.</summary>
    [RelayCommand]
    public void CancelCompanyTemplateOverwrite()
    {
        ClearPendingCompanyTemplateSave();
        CompanyTemplateSaveMessage = "Die gespeicherte Firmenvorlage wurde nicht geändert.";
    }

    /// <summary>
    /// Schließt nur das Seller-Angebot. Der Entwurf und seine PDF-Herkünfte
    /// bleiben unverändert; insbesondere findet kein Store-Zugriff statt.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanDismissOwnCompanyProposal))]
    public void DismissOwnCompanyProposal()
    {
        ClearPendingCompanyTemplateSave();
        SetOwnCompanyProposal(null);
        CompanyTemplateSaveMessage = "Das Angebot wurde geschlossen. Die erkannten Rechnungsdaten bleiben erhalten.";
    }

    private bool CanDismissOwnCompanyProposal() => HasOwnCompanyProposal;

    private async Task PersistCompanyTemplateAsync(
        CompanyTemplateSavePlan plan, CancellationToken cancellationToken)
    {
        await _settingsStore.SaveTemplateAsync(plan.Candidate, cancellationToken)
            .ConfigureAwait(true);

        ClearPendingCompanyTemplateSave();
        SetOwnCompanyProposal(null);
        CompanyTemplateSaveMessage = plan.Warnings.Count == 0
            ? "Die Unternehmensdaten wurden lokal gespeichert."
            : "Die Unternehmensdaten wurden lokal gespeichert. Hinweis: "
              + string.Join(" ", plan.Warnings);
        CompanyTemplateSaved?.Invoke(plan.Candidate);
    }

    private void ClearPendingCompanyTemplateSave()
    {
        _pendingCompanyTemplateSave = null;
        HasCompanyTemplateOverwriteQuestion = false;
        SaveOwnCompanyDataCommand.NotifyCanExecuteChanged();
    }

    private void SetOwnCompanyProposal(DetectedOwnCompanyProposal? proposal)
    {
        if (ReferenceEquals(_ownCompanyProposal, proposal))
        {
            return;
        }

        _ownCompanyProposal = proposal;
        OnPropertyChanged(nameof(HasOwnCompanyProposal));
        OnPropertyChanged(nameof(ShowsCompanyTemplateSaveOffer));
        OnPropertyChanged(nameof(CompanyTemplateSaveOfferText));
        SaveOwnCompanyDataCommand.NotifyCanExecuteChanged();
        DismissOwnCompanyProposalCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Übernimmt eine gespeicherte Firmenvorlage in das Formular.
    ///
    /// Die Entscheidung, welches Feld dabei angefasst wird, trifft
    /// <see cref="CompanyTemplateApplier"/>: Was der Anwender selbst geändert
    /// hat, bleibt stehen.
    /// </summary>
    public void ApplyTemplate(CompanyTemplate template)
        => CompanyTemplateApplier.Apply(Draft, template);

    /// <summary>
    /// Eine in den Einstellungen geänderte Firmenvorlage, über die der Anwender
    /// noch entscheiden muss. Leer, solange nichts zu entscheiden ist.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTemplateQuestion))]
    private CompanyTemplate? _changedTemplate;

    /// <summary>Steht eine Rückfrage zur geänderten Firmenvorlage an?</summary>
    public bool HasTemplateQuestion => ChangedTemplate is not null;

    /// <summary>
    /// Legt eine geänderte Firmenvorlage zur Entscheidung vor.
    ///
    /// Mitten in einem Vorgang wird nichts ungefragt ausgetauscht – im
    /// Formular können längst eigene Angaben stehen. Der Anwender entscheidet,
    /// ob die neuen Verkäuferdaten schon für diese Rechnung gelten sollen.
    /// </summary>
    public void AskAboutChangedTemplate(CompanyTemplate template)
        => ChangedTemplate = template;

    /// <summary>Übernimmt die geänderte Vorlage für die laufende Rechnung.</summary>
    [RelayCommand]
    public void ApplyChangedTemplate()
    {
        if (ChangedTemplate is { } template)
        {
            ApplyTemplate(template);
            RecalculateTotals();
        }

        ChangedTemplate = null;
    }

    /// <summary>Lässt die geänderte Vorlage erst für die nächste Rechnung gelten.</summary>
    [RelayCommand]
    public void KeepCurrentTemplate() => ChangedTemplate = null;
}

/// <summary>Ein Eintrag einer Codeliste, wie ihn ein Auswahlfeld anzeigt.</summary>
public sealed record CodeChoice(string Code, string Name)
{
    /// <summary>Anzeigetext: Code und Klartext, damit beides erkennbar bleibt.</summary>
    public string Display => $"{Code} – {Name}";

    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => Display;
}

/// <summary>Eine Steuerkategorie, wie sie ein Auswahlfeld anzeigt.</summary>
public sealed record VatCategoryChoice(VatCategory Category, string Display)
{
    /// <summary>Vorleseprogramme nennen einen Eintrag so, wie er sich als Text ausgibt.</summary>
    public override string ToString() => Display;
}

/// <summary>Eine Art der Rechnung, wie sie ein Auswahlfeld anzeigt.</summary>
public sealed record InvoiceKindChoice(InvoiceKind Kind, string Display)
{
    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => Display;
}

/// <summary>Rabatt oder Zuschlag, wie ihn ein Auswahlfeld anzeigt.</summary>
public sealed record AllowanceChargeKind(bool IsCharge, string Display)
{
    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => Display;
}
