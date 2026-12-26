using System.Xml.Linq;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Sichert die plattformübergreifend prüfbaren Verträge des WPF-Prüfmodus.
/// Die App selbst zielt auf Windows; deshalb werden Zusammensetzung und XAML
/// wie bei den übrigen Oberflächenwächtern am Quellbestand geprüft.
/// </summary>
public sealed class EInvoiceCheckUiTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void PrüfmodusIstVomErzeugungswizardGetrenntVerdrahtet()
    {
        string composition = ReadApp("App.xaml.cs");
        string mainWindow = ReadApp("Views", "MainWindow.xaml");
        string mainWindowCode = ReadApp("Views", "MainWindow.xaml.cs");
        string mainViewModel = ReadApp("ViewModels", "MainViewModel.cs");

        Assert.Contains("AddSingleton<IEInvoiceCheckService, EInvoiceCheckService>()", composition, StringComparison.Ordinal);
        Assert.Contains("AddTransient<EInvoiceCheckViewModel>()", composition, StringComparison.Ordinal);
        Assert.Contains("AddTransient<EInvoiceCheckWindow>()", composition, StringComparison.Ordinal);

        Assert.Contains("E-Rechn_ung ansehen ...", mainWindow, StringComparison.Ordinal);
        Assert.Contains("OnCheckEInvoiceClicked", mainWindow, StringComparison.Ordinal);
        Assert.Contains("GetRequiredService<EInvoiceCheckWindow>()", mainWindowCode, StringComparison.Ordinal);

        Assert.DoesNotContain("IEInvoiceCheckService", mainViewModel, StringComparison.Ordinal);
        Assert.DoesNotContain("EInvoiceCheckWindow", mainViewModel, StringComparison.Ordinal);
    }

    [Fact]
    public void PrüffensterZeigtDasCoreErgebnisOhneKonformitätsbehauptung()
    {
        string viewModel = ReadApp("ViewModels", "EInvoiceCheckViewModel.cs");
        string window = ReadApp("Views", "Dialogs", "EInvoiceCheckWindow.xaml");
        string zusammen = viewModel + window;

        Assert.Contains("ShowFindings(ergebnis.Report)", viewModel, StringComparison.Ordinal);
        Assert.Contains("ergebnis.Completed", viewModel, StringComparison.Ordinal);
        Assert.Contains("ergebnis.Canceled", viewModel, StringComparison.Ordinal);
        Assert.Contains("ConfigureAwait(true)", viewModel, StringComparison.Ordinal);

        string[] bindungen =
        [
            "Result.SourceFileName",
            "Result.SourceSizeInBytes",
            "Result.SourceSha256",
            "Result.DocumentInfo.PdfVersion",
            "Result.DocumentInfo.EmbeddedFiles",
            "Result.InvoiceSummary.InvoiceNumber",
            "IssueDateText",
            "LineTotalText",
            "TaxBasisTotalText",
            "TaxTotalText",
            "GrandTotalText",
            "DuePayableAmountText",
            "Findings",
        ];

        foreach (string bindung in bindungen)
        {
            Assert.Contains(bindung, window, StringComparison.Ordinal);
        }

        Assert.Contains(
            "keine vollständige EN-16931- oder PDF/A-Konformitätsprüfung",
            window,
            StringComparison.Ordinal);

        string[] unzulässigeAussagen =
        [
            "ist gültig",
            "gültige E-Rechnung",
            "ist normkonform",
            "ist PDF/A-konform",
            "Prüfung bestanden",
        ];

        foreach (string aussage in unzulässigeAussagen)
        {
            Assert.DoesNotContain(aussage, zusammen, StringComparison.OrdinalIgnoreCase);
        }

        Assert.DoesNotContain("Succeeded", zusammen, StringComparison.Ordinal);
        Assert.DoesNotContain("IEInvoiceService", viewModel, StringComparison.Ordinal);
        Assert.DoesNotContain("IFileStorage", viewModel, StringComparison.Ordinal);
        Assert.DoesNotContain("ISettingsStore", viewModel, StringComparison.Ordinal);
        Assert.DoesNotContain("IEmailDraftService", viewModel, StringComparison.Ordinal);
        Assert.DoesNotContain("HttpClient", viewModel, StringComparison.Ordinal);
    }

    /// <summary>
    /// ER-070-LES-01: Zuerst die Rechnung, dahinter die Technik. Beide Hinweise
    /// stehen sichtbar da und nicht nur im Vorlesetext.
    /// </summary>
    [Fact]
    public void ZuerstStehtDieRechnungUndDahinterDieTechnik()
    {
        XDocument window = XDocument.Load(AppPath("Views", "Dialogs", "EInvoiceCheckWindow.xaml"));
        string viewModel = ReadApp("ViewModels", "EInvoiceCheckViewModel.cs");

        XElement[] pages = [.. window.Descendants(Presentation + "TabItem")];

        Assert.Equal(["_Rechnung", "_Technische Angaben"], pages.Select(page => page.Attribute("Header")?.Value));

        string invoice = pages[0].ToString();
        string[] bindings =
        [
            "Page.Sections", "Page.Lines", "Page.MissingLinesText", "Page.ClosingSections", "Page.NotShown",
            "HasPage", "HasNoPage", "HasNotShown", "HasMissingLines", "IsPdf",
        ];

        foreach (string binding in bindings)
        {
            Assert.Contains($"{{Binding {binding}", invoice, StringComparison.Ordinal);
            Assert.Contains($"nameof({binding.Split('.')[0]})", viewModel, StringComparison.Ordinal);
        }

        Assert.Contains("Result.SourceSha256", pages[1].ToString(), StringComparison.Ordinal);

        string[] texts = [.. window.Descendants(Presentation + "TextBlock").Select(t => t.Attribute("Text")?.Value ?? "")];

        Assert.Contains(texts, text => text.Contains("Ob die Rechnung stimmt, wird nicht geprüft", StringComparison.Ordinal));
        Assert.Contains(texts, text => text.Contains("sichtbare Seite der PDF kann davon abweichen", StringComparison.Ordinal));
        Assert.Equal("True", window.Root?.Attribute("AllowDrop")?.Value);

        // Ohne begrenzte Höhe würde WPF alle Zeilen auf einmal aufbauen.
        XElement lines = Assert.Single(
            window.Descendants(Presentation + "DataGrid"),
            grid => grid.Attribute("ItemsSource")?.Value == "{Binding Page.Lines}");
        Assert.NotNull(lines.Attribute("MaxHeight"));
    }

    /// <summary>
    /// ER-070-FIX-03: Beide Seiten lassen sich ohne Maus rollen. Ein Rollbereich
    /// ist von sich aus kein Tab-Halt, und ohne eigene Gruppe gilt der TabIndex der
    /// Karten nicht.
    /// </summary>
    [Fact]
    public void BeideSeitenSindMitDerTastaturErreichbar()
    {
        XDocument window = XDocument.Load(AppPath("Views", "Dialogs", "EInvoiceCheckWindow.xaml"));
        XElement tabs = Assert.Single(window.Descendants(Presentation + "TabControl"));
        int table = (int)Assert.Single(window.Descendants(Presentation + "DataGrid")).Attribute("TabIndex")!;

        Assert.Equal("Local", tabs.Attribute("KeyboardNavigation.TabNavigation")?.Value);
        Assert.All(tabs.Elements(Presentation + "TabItem").Select(page => page.Element(Presentation + "ScrollViewer")!), page =>
        {
            Assert.Equal("True", page.Attribute("Focusable")?.Value);
            Assert.Equal("True", page.Attribute("IsTabStop")?.Value);
            Assert.NotNull(page.Attribute("AutomationProperties.Name"));
            Assert.InRange((int)page.Attribute("TabIndex")!, 1, table - 1);
        });
    }

    /// <summary>
    /// ER-070-FIX-03: Bei 1.000 Positionen endet die Tabelle rechnerisch einen Bruchteil
    /// vor ihrem Ende. Ohne Spielraum bliebe das Mausrad dort stehen.
    /// </summary>
    [Fact]
    public void DasTabellenendeHatSpielraumFürRundung()
        => Assert.Contains(
            "viewer.VerticalOffset >= viewer.ScrollableHeight - 1",
            ReadApp("Views", "Dialogs", "EInvoiceCheckWindow.xaml.cs"),
            StringComparison.Ordinal);

    /// <summary>Was in fremden Rechnungen steht, gehört nicht ins Protokoll.</summary>
    [Fact]
    public void RechnungsinhalteGelangenNichtInsProtokoll()
    {
        string viewModel = ReadApp("ViewModels", "EInvoiceCheckViewModel.cs");
        string[] logging = [.. viewModel.Split('\n').Where(line => line.Contains("Log", StringComparison.Ordinal))];

        Assert.DoesNotContain(logging, line => line.Contains("Page", StringComparison.Ordinal)
                                               || line.Contains("Summary", StringComparison.Ordinal));
    }

    [Fact]
    public void WiederholungUndAbbruchHinterlassenKeinenAltenOderPersistiertenPfad()
    {
        string viewModel = ReadApp("ViewModels", "EInvoiceCheckViewModel.cs");
        string window = ReadApp("Views", "Dialogs", "EInvoiceCheckWindow.xaml");
        string windowCode = ReadApp("Views", "Dialogs", "EInvoiceCheckWindow.xaml.cs");

        int beginn = viewModel.IndexOf("BeginInspection(path);", StringComparison.Ordinal);
        int aufruf = viewModel.IndexOf(".CheckAsync(new CheckEInvoiceRequest(path)", StringComparison.Ordinal);

        Assert.True(beginn >= 0 && aufruf > beginn, "Der alte Anzeigestand muss vor dem Core-Aufruf geleert werden.");
        Assert.Contains("Result = null;", viewModel, StringComparison.Ordinal);
        Assert.Contains("ClearFindings();", viewModel, StringComparison.Ordinal);
        Assert.Contains("SelectedFileName = Path.GetFileName(path);", viewModel, StringComparison.Ordinal);
        Assert.DoesNotContain("FilePath", viewModel, StringComparison.Ordinal);

        Assert.Contains("IncludeCancelCommand = true", viewModel, StringComparison.Ordinal);
        Assert.Contains("InspectCancelCommand", window, StringComparison.Ordinal);
        Assert.Contains("InspectCancelCommand.Execute(null)", windowCode, StringComparison.Ordinal);
    }

    [Fact]
    public void PdfUndCiiLeserWerdenNichtAlsZweitePipelineErzeugt()
    {
        string composition = ReadApp("App.xaml.cs");

        Assert.Contains(
            "(IPdfAttachmentReader)provider.GetRequiredService<IPdfAnalyzer>()",
            composition,
            StringComparison.Ordinal);
        Assert.Contains(
            "(ICiiInvoiceInspector)provider.GetRequiredService<IInvoiceXmlReader>()",
            composition,
            StringComparison.Ordinal);
        Assert.DoesNotContain("AddSingleton<IPdfAttachmentReader, PdfAnalyzer>", composition, StringComparison.Ordinal);
        Assert.DoesNotContain("AddSingleton<ICiiInvoiceInspector, CiiInvoiceReader>", composition, StringComparison.Ordinal);
    }

    [Fact]
    public void EinLangerDateinameVerdrängtAbbruchUndFortschrittNicht()
    {
        XDocument window = XDocument.Load(AppPath("Views", "Dialogs", "EInvoiceCheckWindow.xaml"));
        XElement fileName = Assert.Single(
            window.Descendants(Presentation + "TextBlock"),
            element => (element.Attribute("Text")?.Value ?? string.Empty)
                .Contains("SelectedFileName", StringComparison.Ordinal));

        Assert.Equal("CharacterEllipsis", fileName.Attribute("TextTrimming")?.Value);
        Assert.Equal(Presentation + "Grid", fileName.Parent?.Name);
        Assert.Contains(
            fileName.Parent!.Elements(Presentation + "Grid.ColumnDefinitions")
                .Elements(Presentation + "ColumnDefinition"),
            column => column.Attribute("Width")?.Value == "*");
    }

    private static string ReadApp(params string[] parts)
        => File.ReadAllText(AppPath(parts));

    private static string AppPath(params string[] parts)
        => Path.Combine(
            TestPaths.RepositoryRoot,
            "src",
            "EInvoiceSender.App",
            Path.Combine(parts));
}
