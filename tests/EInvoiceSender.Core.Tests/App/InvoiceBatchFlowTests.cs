using System.Text.RegularExpressions;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Die Anbindung der Rechnungsliste in der Oberfläche (ER-060-BAT-01), geprüft
/// am Quelltext. Die Liste selbst prüft <c>InvoiceBatchTests</c>.
/// </summary>
public sealed class InvoiceBatchFlowTests
{
    /// <summary>
    /// Was beim Wechsel der Rechnung stehen bleiben darf, mit Grund. Alles
    /// andere muss <c>Reset</c> ausdrücklich ablegen.
    /// </summary>
    private static readonly string[] MayStay =
    [
        "Review.OutputDirectory", // Vorgabe des Anwenders, gehört zu keiner Rechnung
        "PdfSelection.IsChecking", // läuft gerade eine Prüfung
        "Generation.IsRunning", // läuft gerade eine Erzeugung
    ];

    /// <summary>
    /// Aus der vorigen Rechnung bleibt nichts stehen: Jedes gebundene Feld und
    /// jede Liste der fünf Schritte steht in der zugehörigen Reset-Methode. Die
    /// Felder des Formulars selbst prüft <c>InvoiceDraftResetTests</c>.
    /// </summary>
    [Theory]
    [InlineData("PdfSelection", 6)]
    [InlineData("InvoiceData", 8)]
    [InlineData("Review", 7)]
    [InlineData("Generation", 2)]
    [InlineData("Result", 6)]
    public void JedesFeldJedesSchrittsWirdZurückgesetzt(string step, int atLeast)
    {
        string source = Source("ViewModels", step + "ViewModel.cs");
        string reset = Body(source, "public void Reset()");
        reset += source.Contains("private void ClearDetection()", StringComparison.Ordinal)
            ? Body(source, "private void ClearDetection()")
            : string.Empty;

        string[] fields =
        [
            .. Regex.Matches(source, @"\[ObservableProperty\][^;]*?private\s+[\w<>?.]+\s+_(\w+)\s*[=;]")
                .Select(m => char.ToUpperInvariant(m.Groups[1].Value[0]) + m.Groups[1].Value[1..]),
            .. Regex.Matches(source, @"public ObservableCollection<\w+> (\w+)").Select(m => m.Groups[1].Value),
        ];

        Assert.True(fields.Length >= atLeast, $"In {step} nur {fields.Length} Felder gefunden.");
        Assert.Contains("ClearFindings()", reset, StringComparison.Ordinal);

        string[] forgotten =
        [
            .. fields
                .Where(field => !MayStay.Contains($"{step}.{field}"))
                .Where(field => !Regex.IsMatch(reset, $@"\b{field}(\.Clear\(\)| = )")),
        ];

        Assert.True(forgotten.Length == 0, $"{step} setzt nicht zurück: {string.Join(", ", forgotten)}");
    }

    [Fact]
    public void JederWechselGehtDenWegVonNeueRechnung()
    {
        string main = MainSource();
        string leave = Body(main, "private async Task LeaveInvoiceAsync(");

        Assert.Contains("PdfSelection.Reset()", leave, StringComparison.Ordinal);
        Assert.Contains("_shownPdf = null", leave, StringComparison.Ordinal);
        Assert.Contains("BeginInvoiceAsync(", leave, StringComparison.Ordinal);

        string show = Body(main, "private async Task ShowCurrentAsync(");
        Assert.InRange(
            show.IndexOf("LeaveInvoiceAsync(", StringComparison.Ordinal),
            0,
            show.IndexOf("InspectCurrentAsync(", StringComparison.Ordinal));

        // Nur ShowCurrentAsync und der unveränderte Weg der einzelnen PDF prüfen eine Datei.
        Assert.Equal(1, Count(main, "PdfSelection.InspectAsync("));
        Assert.Equal(2, Count(main, "await InspectCurrentAsync("));
        Assert.Equal(2, Count(main, "await LeaveInvoiceAsync(") - Count(Body(main, "StartOverAsync("), "await LeaveInvoiceAsync("));
    }

    /// <summary>Beide Zustimmungen gelten nur für die eine Datei.</summary>
    [Theory]
    [InlineData("public async Task InspectAsync(")]
    [InlineData("public void Reset()")]
    public void ZustimmungenBeginnenBeiJederPdfMitNein(string method)
    {
        string body = Body(Source("ViewModels", "PdfSelectionViewModel.cs"), method);

        Assert.Contains("RasterFallbackConfirmed = false", body, StringComparison.Ordinal);
        Assert.Contains("XmlOnlyConfirmed = false", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Erzeugt wird nur die eine bestätigte Rechnung, und nur dadurch gilt sie
    /// als fertig.
    /// </summary>
    [Fact]
    public void EsGibtKeinenWegMehrereAufEinmalZuErzeugen()
    {
        string main = MainSource();

        Assert.Equal(1, Count(main, "Generation.RunAsync("));
        Assert.Equal(1, Count(main, "await GenerateAsync("));
        Assert.Contains(
            "case WizardStep.Review when Review.ContentMatchConfirmed:\n                await GenerateAsync(",
            main, StringComparison.Ordinal);
        Assert.Equal(1, Count(main, "BatchPdfState.Done"));

        string generate = Body(main, "private async Task GenerateAsync(");
        Assert.InRange(
            generate.IndexOf("BatchPdfState.Done", StringComparison.Ordinal),
            generate.IndexOf("if (result.Succeeded)", StringComparison.Ordinal),
            generate.IndexOf("else", StringComparison.Ordinal));
    }

    /// <summary>
    /// ER-060-FIX-01: Eine hereingezogene PDF ersetzt die bisherige nur in
    /// Schritt 1. Sonst entstünde aus der neuen PDF eine E-Rechnung mit den
    /// bestätigten Angaben der alten.
    /// </summary>
    [Fact]
    public void AbSchrittZweiErsetztKeineDateiDieRechnungInArbeit()
    {
        string take = Body(MainSource(), "public async Task TakeFilesAsync(");

        Assert.Contains(
            "bool startsAnew = CurrentStep == WizardStep.SelectPdf\n"
            + "            && !_batch.HasSeveral && !IsBusy && !PdfSelection.IsChecking;",
            take, StringComparison.Ordinal);

        string[] replacing = [.. take.Split("if (").Where(part => part.Contains("_batch.Start(", StringComparison.Ordinal))];

        Assert.Equal(2, replacing.Length);
        Assert.All(replacing, part => Assert.StartsWith("startsAnew", part, StringComparison.Ordinal));
    }

    [Fact]
    public void NeueRechnungFragtBevorSieDieListeVerwirft()
    {
        string body = Body(MainSource(), "public async Task StartOverAsync(");
        int question = body.IndexOf("ConfirmDiscardingBatch?.Invoke(", StringComparison.Ordinal);

        Assert.InRange(question, 0, body.IndexOf("_batch.Clear()", StringComparison.Ordinal));
        Assert.Contains("OpenCount: > 0", body, StringComparison.Ordinal);
        Assert.Contains(
            "viewModel.ConfirmDiscardingBatch = ConfirmDiscardingBatch;",
            Source("Views", "MainWindow.xaml.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Ohne Benachrichtigung bliebe eine Schaltfläche nach der Prüfung oder
    /// Erzeugung gesperrt.
    /// </summary>
    [Theory]
    [InlineData("SkipInvoiceCommand")]
    [InlineData("NextInvoiceCommand")]
    [InlineData("OpenListedCommand")]
    public void DieBefehleDerListeErfahrenJedeÄnderung(string command)
    {
        string main = MainSource();

        Assert.Contains(
            $"{command}.NotifyCanExecuteChanged()", Body(main, "private void NotifyBatchCommands()"),
            StringComparison.Ordinal);
        Assert.Contains($"[NotifyCanExecuteChangedFor(nameof({command}))]", main, StringComparison.Ordinal);
        Assert.Contains("NotifyBatchCommands()", Body(main, "private void ShowBatch()"), StringComparison.Ordinal);
    }

    [Fact]
    public void AuswahlUndHereinziehenNehmenMehrerePdfsAn()
    {
        string dialog = Source("Views", "Steps", "PdfSelectionView.xaml.cs");

        Assert.Contains("Multiselect = true", dialog, StringComparison.Ordinal);
        Assert.Contains("TakeFilesAsync(dialog.FileNames)", dialog, StringComparison.Ordinal);
        Assert.Contains("TakeFilesAsync(files)", Source("Views", "MainWindow.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void DieListeSagtDassSieNichtGespeichertWird()
    {
        string view = Source("Views", "InvoiceBatchView.xaml");

        Assert.Contains("Die Liste wird nicht gespeichert.", view, StringComparison.Ordinal);
        Assert.Contains("{Binding BatchPosition, Mode=OneWay}", view, StringComparison.Ordinal);
        Assert.Contains("{Binding StateText}", view, StringComparison.Ordinal);
        Assert.Contains("{Binding ShowsBatch,", Source("Views", "MainWindow.xaml"), StringComparison.Ordinal);
    }

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    private static string MainSource() => Source("ViewModels", "MainViewModel.cs");

    private static string Source(params string[] path)
        => File.ReadAllText(Path.Combine([TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", .. path]))
            .ReplaceLineEndings("\n");

    private static string Body(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"{signature} nicht gefunden.");

        int end = source.IndexOf("\n    }\n", start, StringComparison.Ordinal);

        return source[start..end];
    }
}
