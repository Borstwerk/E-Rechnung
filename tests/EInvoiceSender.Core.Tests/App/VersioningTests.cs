using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// Hält die Produktversion als eine einzige, gemeinsam verwendete Quelle fest.
///
/// Die Versionsnummer gehört in <c>Directory.Build.props</c>. Projekte,
/// Skripte und CI dürfen keine zweite aktive Produktversion einführen. Die
/// veröffentlichte Anwendung zeigt den aus ihrer Assembly gelesenen Wert.
/// </summary>
public sealed class VersioningTests
{
    private static readonly string[] ProductVersionProperties =
    [
        "VersionPrefix", "Version", "AssemblyVersion", "FileVersion",
        "InformationalVersion", "ProductVersion",
    ];

    [Fact]
    public void DieFreigegebeneProduktversionIst050()
    {
        XDocument buildProps = XDocument.Load(
            Path.Combine(TestPaths.RepositoryRoot, "Directory.Build.props"));

        Assert.Equal("0.5.0", Assert.Single(buildProps.Descendants("VersionPrefix")).Value);
    }

    [Fact]
    public void VersionPrefixIstDieEinzigeAktiveProduktversionsquelle()
    {
        var definitions =
            from path in ProjectFiles.With(".props", ".csproj", ".wixproj")
            from element in XDocument.Load(path).Descendants()
            where ProductVersionProperties.Contains(element.Name.LocalName, StringComparer.Ordinal)
            select new
            {
                Path = ProjectFiles.Relative(path),
                Name = element.Name.LocalName,
                Value = element.Value.Trim(),
            };

        var definition = Assert.Single(definitions);

        Assert.Equal("Directory.Build.props", definition.Path);
        Assert.Equal("VersionPrefix", definition.Name);
        Assert.Matches(@"^\d+\.\d+\.\d+$", definition.Value);
    }

    /// <summary>
    /// Danach richtet sich der Hinweis auf neue Versionen. Fehlt das Datum
    /// oder ist es unlesbar, bliebe der Hinweis unbemerkt aus.
    /// </summary>
    [Fact]
    public void DasVeröffentlichungsdatumStehtEinmalNebenDerVersionUndLandetInDerProgrammdatei()
    {
        XElement releaseDate = Assert.Single(
            ProjectFiles.With(".props", ".csproj", ".wixproj")
                .SelectMany(path => XDocument.Load(path).Descendants("ReleaseDate")));
        string app = Path.Combine(TestPaths.RepositoryRoot, "src", "EInvoiceSender.App");
        XElement metadata = Assert.Single(
            XDocument.Load(Path.Combine(app, "EInvoiceSender.App.csproj")).Descendants("AssemblyMetadata"));

        Assert.NotNull(releaseDate.Parent?.Element("VersionPrefix"));
        Assert.True(
            DateOnly.TryParseExact(
                releaseDate.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
            $"'{releaseDate.Value}' ist kein Datum der Form JJJJ-MM-TT.");
        Assert.Equal("ReleaseDate", metadata.Attribute("Include")?.Value);
        Assert.Equal("$(ReleaseDate)", metadata.Attribute("Value")?.Value);
        Assert.Contains(
            "\"yyyy-MM-dd\"",
            File.ReadAllText(Path.Combine(app, "Services", "ProgramVersion.cs")),
            StringComparison.Ordinal);
    }

    [Fact]
    public void InstallerÜbernimmtVersionPrefixOhneEigeneProductVersion()
    {
        string projectPath = Path.Combine(
            TestPaths.RepositoryRoot, "installer", "EInvoiceSender.Setup",
            "EInvoiceSender.Setup.wixproj");
        XDocument project = XDocument.Load(projectPath);
        string constants = Assert.Single(
            project.Descendants(), e => e.Name.LocalName == "DefineConstants").Value;

        Assert.Contains("ProductVersion=$(VersionPrefix);", constants, StringComparison.Ordinal);
        Assert.DoesNotContain(
            project.Descendants(), e => e.Name.LocalName == "ProductVersion");
    }

    [Fact]
    public void BuildUndCiSetzenKeineUnabhängigeProductVersion()
    {
        string[] paths =
        [
            Path.Combine(TestPaths.RepositoryRoot, ".github", "workflows", "ci.yml"),
            Path.Combine(TestPaths.RepositoryRoot, "build", "Build.ps1"),
            Path.Combine(TestPaths.RepositoryRoot, "build", "Publish.ps1"),
            Path.Combine(TestPaths.RepositoryRoot, "build", "Build-Installer.ps1"),
            Path.Combine(TestPaths.RepositoryRoot, "build", "Build-Release.ps1"),
        ];

        foreach (string path in paths)
        {
            string text = File.ReadAllText(path);

            Assert.DoesNotContain("-p:ProductVersion", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void ÜberAnzeigeLiestDieInformationsversionOhneBuildmetadaten()
    {
        string app = Path.Combine(TestPaths.RepositoryRoot, "src", "EInvoiceSender.App");
        string source = File.ReadAllText(Path.Combine(app, "Services", "ProgramVersion.cs"));
        string about = File.ReadAllText(Path.Combine(app, "Views", "Dialogs", "AboutWindow.xaml.cs"));

        Assert.Contains("ProgramVersion.Text", about, StringComparison.Ordinal);
        Assert.Contains("AssemblyInformationalVersionAttribute", source, StringComparison.Ordinal);
        Assert.Contains("IndexOf('+', StringComparison.Ordinal)", source, StringComparison.Ordinal);
        Assert.False(
            Regex.IsMatch(source + about, @"\b\d+\.\d+\.\d+\b", RegexOptions.CultureInvariant),
            "Die Über-Anzeige darf keine Produktversion fest eintragen.");
    }
}
