using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// „Nach neuer Version sehen“ öffnet nur den Browser (ER-035-UPD-01). Die
/// Anwendung selbst baut keine Verbindung auf.
/// </summary>
public sealed class UpdateLinkTests
{
    private const string LatestRelease = "https://github.com/Borstwerk/E-Rechnung/releases/latest";

    [Fact]
    public void DieAdresseIstFestUndNenntWederVersionNochRechnerNochNutzer()
    {
        Assert.Equal(LatestRelease, ProjectLinks.LatestRelease.AbsoluteUri);
        Assert.Empty(ProjectLinks.LatestRelease.Query);
        Assert.Empty(ProjectLinks.LatestRelease.Fragment);
    }

    [Fact]
    public void DasÜberFensterÖffnetDieAdresseNurAufKnopfdruck()
    {
        string view = AboutWindow(".xaml");
        string code = AboutWindow(".xaml.cs");

        Assert.Contains("Content=\"Nach neuer _Version sehen\"", view, StringComparison.Ordinal);
        Assert.Contains("Click=\"OnLookForNewVersionClicked\"", view, StringComparison.Ordinal);

        int handler = code.IndexOf("void OnLookForNewVersionClicked(", StringComparison.Ordinal);
        int open = code.IndexOf(".OpenUriAsync(", StringComparison.Ordinal);

        Assert.True(handler >= 0 && open > handler, "Die Seite wird außerhalb des Knopfes geöffnet.");
        Assert.Equal(open, code.LastIndexOf(".OpenUriAsync(", StringComparison.Ordinal));
        Assert.Contains("OpenUriAsync(ProjectLinks.LatestRelease)", code, StringComparison.Ordinal);
    }

    [Fact]
    public void DieAdresseLässtSichImFensterLesenUndKopieren()
    {
        string view = AboutWindow(".xaml");
        int box = view.IndexOf("<TextBox x:Name=\"Downloadseite\"", StringComparison.Ordinal);

        Assert.True(box >= 0, "Die Adresse steht nicht als kopierbarer Text im Fenster.");

        string element = view[box..view.IndexOf("/>", box, StringComparison.Ordinal)];

        Assert.Contains("IsReadOnly=\"True\"", element, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=", element, StringComparison.Ordinal);
        Assert.Contains(
            "Downloadseite.Text = ProjectLinks.LatestRelease.AbsoluteUri",
            AboutWindow(".xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void DasProgrammEnthältKeineNetzwerkfunktion()
    {
        string[] network =
        [
            "System.Net.Http", "HttpClient", "WebRequest", "WebClient", "System.Net.Sockets",
            "TcpClient", "UdpClient", "WebSocket", "Dns.Get",
        ];

        string[] violations =
        [
            .. ProjectFiles.With(".cs")
                .Where(path => ProjectFiles.Relative(path).Replace('\\', '/').StartsWith("src/", StringComparison.Ordinal))
                .SelectMany(path => network
                    .Where(term => File.ReadAllText(path).Contains(term, StringComparison.Ordinal))
                    .Select(term => $"{ProjectFiles.Relative(path)}: {term}")),
        ];

        Assert.Empty(violations);
    }

    private static string AboutWindow(string extension)
        => File.ReadAllText(Path.Combine(
            TestPaths.RepositoryRoot, "src", "EInvoiceSender.App", "Views", "Dialogs", "AboutWindow" + extension));
}
