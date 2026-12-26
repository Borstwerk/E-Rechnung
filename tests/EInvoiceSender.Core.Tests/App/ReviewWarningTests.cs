using EInvoiceSender.Core.Tests.Support;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-070-FIX-01 – Warnungen stehen in Schritt 3, also bevor die Datei entsteht.
/// Bei der Abnahme erschienen sie erst in Schritt 5, und Schritt 3 meldete
/// „vollständig und in sich stimmig“.
/// </summary>
public sealed class ReviewWarningTests
{
    private const string Consistent = "Die Angaben sind vollständig und in sich stimmig.";

    [Fact]
    public void OhneBefundIstAllesStimmig()
        => Assert.Equal(Consistent, FormStatusText.For(ValidationReport.Empty));

    [Fact]
    public void EinHinweisAlleinÄndertDieMeldungNicht()
        => Assert.Equal(Consistent, FormStatusText.For(new ValidationReportBuilder().Information("X", "x").Build()));

    [Fact]
    public void MitWarnungHeißtEsNichtStimmig()
    {
        ValidationReportBuilder report = new ValidationReportBuilder().Warning("X", "x");

        Assert.Equal(
            "Die E-Rechnung kann erzeugt werden. Bitte beachten Sie vorher 1 Warnung.",
            FormStatusText.For(report.Build()));
        Assert.Equal(
            "Die E-Rechnung kann erzeugt werden. Bitte beachten Sie vorher 2 Warnungen.",
            FormStatusText.For(report.Warning("Y", "y").Build()));
    }

    [Fact]
    public void EinFehlerHatVorrangVorWarnungen()
    {
        ValidationReportBuilder report = new ValidationReportBuilder().Warning("X", "x").Error("Y", "y");

        Assert.Equal("1 Angabe muss noch korrigiert werden.", FormStatusText.For(report.Build()));
        Assert.Equal("2 Angaben müssen noch korrigiert werden.", FormStatusText.For(report.Error("Z", "z").Build()));
    }

    /// <summary>Unter den Angaben müsste man erst rollen, um sie zu sehen.</summary>
    [Fact]
    public void WarnungenStehenInSchritt3ÜberDenAngaben()
    {
        string view = Read("ReviewView.xaml");
        int findings = view.IndexOf("ItemsSource=\"{Binding Findings}\"", StringComparison.Ordinal);

        Assert.InRange(findings, 0, view.IndexOf("Text=\"Erfasste Kerndaten\"", StringComparison.Ordinal));
        Assert.Contains("Review.ShowWarnings(InvoiceData.Findings);", Read("MainViewModel.cs"), StringComparison.Ordinal);
        Assert.Contains("FormStatusText.For(", Read("InvoiceDataViewModel.cs"), StringComparison.Ordinal);
    }

    private static string Read(string file)
        => File.ReadAllText(ProjectFiles.With(Path.GetExtension(file)).Single(path => Path.GetFileName(path) == file));
}
