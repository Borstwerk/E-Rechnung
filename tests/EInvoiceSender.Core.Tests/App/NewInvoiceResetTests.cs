using System.Text.RegularExpressions;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Prüft, dass „Neue Rechnung“ jeden Schritt zurücksetzt und die dauerhaften
/// Vorgaben des Anwenders wieder lädt.
///
/// **Der Fehler:** <c>StartOver</c> setzte <c>PdfSelection</c>, <c>Review</c>,
/// <c>Generation</c> und <c>Result</c> zurück – <c>InvoiceData</c> nicht. Die
/// Rechnungsdaten des vorigen Vorgangs blieben im Formular stehen.
///
/// **Warum als Quelltext:** Die ViewModels liegen in <c>EInvoiceSender.App</c>,
/// einem WPF-Projekt; ein Testprojekt mit Verweis darauf liefe nur unter
/// Windows. Die Liste der Schritte liest der Test aus dem ViewModel selbst –
/// ein neu hinzugefügter Schritt muss damit von selbst auch zurückgesetzt
/// werden, sonst schlägt der Test fehl. Was <c>Reset</c> im Entwurf
/// tatsächlich bewirkt, prüft <c>InvoiceDraftResetTests</c> zur Laufzeit.
/// </summary>
public sealed class NewInvoiceResetTests
{
    [Fact]
    public void NeueRechnungSetztJedenSchrittZurück()
    {
        string body = MethodBody("MainViewModel.cs", "LeaveInvoiceAsync")
                      + MethodBody("MainViewModel.cs", "BeginInvoiceAsync");

        string[] vergessen = [.. StepProperties().Where(step => !body.Contains($"{step}.Reset()", StringComparison.Ordinal))];

        Assert.True(
            vergessen.Length == 0,
            $"Diese Schritte setzt StartOverAsync nicht zurück: {string.Join(", ", vergessen)}. "
            + "Nach „Neue Rechnung“ stehen dort noch die Daten des vorigen Vorgangs.");
    }

    /// <summary>
    /// Ohne diese Prüfung wäre der Test oben wertlos: Findet er keine
    /// Schritte, ist die Liste der vergessenen leer.
    /// </summary>
    [Fact]
    public void EsGibtÜberhauptSchritteZuPrüfen()
    {
        string[] schritte = [.. StepProperties()];

        Assert.True(schritte.Length >= 5, $"Nur {schritte.Length} Schritte gefunden.");
        Assert.Contains("InvoiceData", schritte);
    }

    /// <summary>
    /// Nach dem Zurücksetzen müssen die dauerhaften Vorgaben wieder in das
    /// Formular – eigene Firma, Bankverbindung, Standardwährung,
    /// Zahlungsbedingungen, Ausgabeordner, E-Mail-Vorgaben. Sie kommen aus der
    /// gespeicherten Vorlage, und zwar frisch von der Festplatte.
    /// </summary>
    [Fact]
    public void NeueRechnungLädtDieGespeichertenVorgabenWieder()
    {
        Assert.Contains(
            "LeaveInvoiceAsync(", MethodBody("MainViewModel.cs", "StartOverAsync"), StringComparison.Ordinal);
        Assert.Contains(
            "BeginInvoiceAsync(", MethodBody("MainViewModel.cs", "LeaveInvoiceAsync"), StringComparison.Ordinal);

        string body = MethodBody("MainViewModel.cs", "BeginInvoiceAsync");

        Assert.Contains("LoadTemplateAsync", body, StringComparison.Ordinal);

        int reset = body.LastIndexOf(".Reset()", StringComparison.Ordinal);
        int laden = body.IndexOf("LoadTemplateAsync", StringComparison.Ordinal);

        Assert.True(
            laden > reset,
            "Die Vorlage wird geladen, bevor der letzte Schritt zurückgesetzt ist. Das "
            + "Zurücksetzen würde die gerade eingetragenen Vorgaben wieder löschen.");
    }

    /// <summary>
    /// Das Formular selbst muss alles ablegen, was zur alten Rechnung gehört:
    /// Inhalt, Vorbefüllungshinweis, ausgewählte Zeile, Summen und Befunde.
    /// </summary>
    [Theory]
    [InlineData("Draft.Reset()")]
    [InlineData("Prefill = null")]
    [InlineData("SelectedLine = null")]
    [InlineData("Totals = null")]
    [InlineData("ClearFindings()")]
    public void DasFormularLegtAllesAusDemVorigenVorgangAb(string erwartet)
    {
        string body = MethodBody("InvoiceDataViewModel.cs", "Reset");

        Assert.Contains(erwartet, body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Eine Änderung in den Einstellungen soll für den nächsten Vorgang
    /// gelten, ohne dass die Anwendung neu gestartet werden muss – aber sie
    /// darf keine bereits erfassten Rechnungsdaten überschreiben.
    /// </summary>
    [Fact]
    public void GeänderteEinstellungenGreifenNurVorDemErstenVorgang()
    {
        string body = MethodBody("MainViewModel.cs", "ApplyChangedTemplateAsync");

        Assert.Contains("_formWasOpened", body, StringComparison.Ordinal);
        Assert.Contains("LoadTemplateAsync", body, StringComparison.Ordinal);

        int sperre = body.IndexOf("_formWasOpened", StringComparison.Ordinal);
        int laden = body.IndexOf("LoadTemplateAsync", StringComparison.Ordinal);

        Assert.True(
            sperre < laden,
            "Die Vorlage wird geladen, bevor geprüft ist, ob das Formular schon offen war. "
            + "Damit überschriebe eine Einstellungsänderung eingetippte Rechnungsdaten.");
    }

    /// <summary>Das Fenster muss die Übernahme nach dem Dialog auch anstoßen.</summary>
    [Fact]
    public void DasFensterÜbernimmtDieVorgabenNachDemSchließenDesDialogs()
    {
        string quelle = Source("MainWindow.xaml.cs");

        Assert.Contains("ShowDialog()", quelle, StringComparison.Ordinal);
        Assert.Contains("ApplyChangedTemplateAsync", quelle, StringComparison.Ordinal);
    }

    /// <summary>
    /// ER-033-UI-01: Mit einer neu eingelesenen PDF beginnt Schritt 2 oben,
    /// sonst läge der Hinweis zur Vorbefüllung außerhalb des Sichtbaren.
    /// Zurück aus Schritt 3 oder bei einem Befund bleibt die Stelle erhalten;
    /// deshalb darf es genau einen Auslöser geben, und zwar nur beim Weg aus
    /// Schritt 1 mit einer anderen PDF.
    /// </summary>
    [Fact]
    public void SchrittZweiBeginntNurMitEinerNeuenPdfOben()
    {
        string quelle = Source("MainViewModel.cs");
        string body = MethodBody("MainViewModel.cs", "GoForwardAsync");
        string ausSchrittEins = body[
            body.IndexOf("case WizardStep.SelectPdf", StringComparison.Ordinal)..body.IndexOf("case WizardStep.EnterData", StringComparison.Ordinal)];

        Assert.Single(Regex.Matches(quelle, @"InvoiceData\.ShowFromTop\(\)"));
        Assert.Matches(
            @"if \(_shownPdf != PdfSelection\.ContentId\)\s*\{[^}]*InvoiceData\.ShowFromTop\(\)",
            ausSchrittEins);
    }

    /// <summary>
    /// ER-033-UI-02: Eine andere PDF beginnt eine neue Rechnung, und zwar
    /// bevor das Formular aus ihr gefüllt wird. Sonst stünden dort weiter die
    /// Angaben der vorigen.
    /// </summary>
    [Fact]
    public void AnderePdfBeginntVorDemVorbefüllenEinNeuesFormular()
    {
        string body = MethodBody("MainViewModel.cs", "GoForwardAsync");
        Match neu = Regex.Match(
            body, @"_shownPdf is not null && _shownPdf != PdfSelection\.ContentId.*?BeginInvoiceAsync\(",
            RegexOptions.Singleline);

        Assert.True(neu.Success);
        Assert.True(neu.Index + neu.Length < body.IndexOf("PrefillFromDetectionAsync(", StringComparison.Ordinal));

        string beginn = MethodBody("MainViewModel.cs", "BeginInvoiceAsync");
        Assert.Contains("_hasPrefilled = false", beginn, StringComparison.Ordinal);
        Assert.Contains("_confirmedInvoice = null", beginn, StringComparison.Ordinal);
    }

    /// <summary>
    /// Die Prüfung einer Datei verwirft zuerst, was zur vorigen gehört, und
    /// erkennt dieselbe Datei an ihrem Inhalt.
    /// </summary>
    [Fact]
    public void DiePdfAuswahlVerwirftDasErgebnisDerVorigenDatei()
    {
        string body = MethodBody("PdfSelectionViewModel.cs", "InspectAsync");
        int analyse = body.IndexOf("AnalyzePdfAsync", StringComparison.Ordinal);

        Assert.InRange(body.IndexOf("ClearDetection()", StringComparison.Ordinal), 0, analyse);
        Assert.Contains("ContentId = ", body, StringComparison.Ordinal);
        Assert.Contains(
            "SHA256.HashDataAsync", MethodBody("PdfSelectionViewModel.cs", "ReadContentIdAsync"),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Der Bericht liegt vor der Erkennung vor. Ginge es dann schon weiter,
    /// käme die neue PDF ohne ihre Angaben in Schritt 2 an.
    /// </summary>
    [Fact]
    public void WährendDerPrüfungGehtEsNichtWeiter()
    {
        Assert.Contains(
            "SelectPdf when PdfSelection.IsSuitable && !PdfSelection.IsChecking:",
            MethodBody("MainViewModel.cs", "GoForwardAsync"), StringComparison.Ordinal);
        Assert.Matches(
            @"SelectPdf => PdfSelection\.IsSuitable && !PdfSelection\.IsChecking && !IsBusy",
            Source("MainViewModel.cs"));
    }

    /// <summary>Die Ansicht muss die Meldung auch hören und umsetzen.</summary>
    [Fact]
    public void DieAnsichtRolltAufDieMeldungHinNachOben()
    {
        string ansicht = Source("InvoiceDataView.xaml.cs");

        Assert.Contains("ShowFromTopRequested +=", ansicht, StringComparison.Ordinal);
        Assert.Contains("ShowFromTopRequested -=", ansicht, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(ansicht, @"ScrollToTop\(\)"));
        Assert.Contains(
            "ShowFromTopRequested?.Invoke",
            MethodBody("InvoiceDataViewModel.cs", "ShowFromTop"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Die Schritte des Assistenten, aus dem ViewModel gelesen: jede
    /// öffentliche Eigenschaft, deren Typ auf <c>ViewModel</c> endet.
    /// </summary>
    private static IEnumerable<string> StepProperties()
        => Regex
            .Matches(Source("MainViewModel.cs"), @"public\s+(\w+ViewModel)\s+(\w+)\s*\{\s*get")
            .Select(m => m.Groups[2].Value);

    /// <summary>
    /// Schneidet den Rumpf einer Methode heraus – von ihrer geschweiften
    /// Klammer bis zur zugehörigen schließenden.
    /// </summary>
    private static string MethodBody(string file, string method)
    {
        string quelle = Source(file);
        // Nur die Vereinbarung zählt, nicht eine frühere Aufrufstelle.
        Match start = Regex.Match(quelle, $@"\b(?:void|Task(?:<\w+>)?) {method}\(");

        Assert.True(start.Success, $"{method} nicht in {file} gefunden.");

        int open = quelle.IndexOf('{', start.Index);

        Assert.True(open >= 0, $"{method} in {file} hat keinen Rumpf.");

        int depth = 0;

        for (int i = open; i < quelle.Length; i++)
        {
            depth += quelle[i] switch { '{' => 1, '}' => -1, _ => 0 };

            if (depth == 0)
            {
                return quelle[open..(i + 1)];
            }
        }

        throw new InvalidOperationException($"Der Rumpf von {method} endet nicht.");
    }

    private static string Source(string file)
        => File.ReadAllText(
            ProjectFiles.With(".cs").Single(p => Path.GetFileName(p) == file));
}
