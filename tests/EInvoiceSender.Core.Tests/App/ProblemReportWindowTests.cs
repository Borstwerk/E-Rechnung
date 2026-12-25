using System.Text.RegularExpressions;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-041-REP-01 – das Fenster „Problem melden“. Es sendet nichts und sagt
/// vorher, dass Meldungen öffentlich sind.
/// </summary>
public sealed class ProblemReportWindowTests
{
    [Theory]
    [InlineData("Views/Dialogs/AboutWindow.xaml")]
    [InlineData("Views/Steps/InvoiceDataView.xaml")]
    [InlineData("Views/MainWindow.xaml")]
    public void DasFensterIstErreichbar(string view)
    {
        Assert.Contains("Click=\"OnReportProblemClicked\"", Source(view), StringComparison.Ordinal);
        Assert.Contains("ProblemReportWindow.Open(", Source(view + ".cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void NachEinerStörungWirdEsAngebotenUndNichtVonSelbstGeöffnet()
        => Assert.Matches(
            @"if \(answer == MessageBoxResult\.Yes\)\s*\{[^}]*ProblemReportWindow\.Open\(MainWindow, error\)",
            Source("App.xaml.cs"));

    [Theory]
    [InlineData("Meldungen sind öffentlich")]
    [InlineData("GitHub-Konto")]
    [InlineData("keine echte Rechnung")]
    [InlineData("sendet nichts")]
    public void DerHinweisStehtÜberDenKnöpfen(string hint)
    {
        string view = Source("Views/Dialogs/ProblemReportWindow.xaml");
        int position = view.LastIndexOf(hint, StringComparison.Ordinal);

        Assert.InRange(position, 0, view.IndexOf("Click=", StringComparison.Ordinal));
    }

    [Fact]
    public void DerTextLässtSichÄndern()
        => Assert.DoesNotContain(
            "IsReadOnly", Source("Views/Dialogs/ProblemReportWindow.xaml"), StringComparison.Ordinal);

    /// <summary>Der Browser öffnet nur auf Knopfdruck und nur mit der festen Adresse.</summary>
    [Fact]
    public void DasFormularÖffnetNurAufKnopfdruckOhneDenText()
    {
        string code = Source("Views/Dialogs/ProblemReportWindow.xaml.cs");

        Assert.Single(Regex.Matches(code, "OpenUriAsync"));
        Assert.Matches(
            @"void OnOpenFormClicked\([^)]*\)\s*=> await _shellService\s*"
            + @"\.OpenUriAsync\(ProjectLinks\.BugReport\(ProgramVersion\.Text, Environment\.OSVersion\.Version\)\)",
            code);
    }

    /// <summary>Uri.ToString() macht aus „%20“ wieder ein Leerzeichen.</summary>
    [Fact]
    public void AdressenWerdenKodiertÜbergeben()
        => Assert.Contains(
            "StartAsync(uri.AbsoluteUri)", Source("Services/WindowsShellService.cs"), StringComparison.Ordinal);

    private static string Source(string path)
        => File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", path));
}
