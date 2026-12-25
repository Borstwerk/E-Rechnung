using System.Xml.Linq;
using EInvoiceSender.Core.Security;
using EInvoiceSender.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.IntegrationTests;

/// <summary>Das Urteil des KoSIT-Validators über eine Datei.</summary>
/// <param name="Scenario">
/// Das angewendete Prüfszenario. Ohne diesen Namen sagt „angenommen“ nichts:
/// Eine Datei mit falscher Kennung liefe als gewöhnliche EN-16931-Rechnung
/// durch, ohne dass eine einzige XRechnung-Regel gegriffen hätte.
/// </param>
/// <param name="Accepted">Empfiehlt der Validator die Annahme?</param>
/// <param name="Errors">Kennungen der verletzten Regeln.</param>
/// <param name="Warnings">Kennungen der gemeldeten Warnungen.</param>
internal sealed record KositVerdict(
    string Scenario, bool Accepted, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings)
{
    public bool WasCheckedAsXRechnung => Scenario.Contains("XRechnung", StringComparison.Ordinal);
}

/// <summary>
/// Der amtliche XRechnung-Validator der KoSIT, nur für Tests (ER-040-XML-01).
///
/// Er gehört nicht zur Anwendung und nicht in den Installer. Alle Dateien eines
/// Tests laufen in **einem** Java-Aufruf; der Start der Laufzeit kostet mehr als
/// die Prüfungen selbst.
/// </summary>
internal static class KositValidator
{
    private static readonly XNamespace Report = "http://www.xoev.de/de/validator/varl/1";
    private static readonly XNamespace Scenarios = "http://www.xoev.de/de/validator/framework/1/scenarios";

    public static async Task<IReadOnlyDictionary<string, KositVerdict>> CheckAsync(
        string repositoryRoot,
        IReadOnlyDictionary<string, byte[]> files,
        CancellationToken cancellationToken)
    {
        (string jar, string configuration) = Require(repositoryRoot);
        string directory = Path.Combine(Path.GetTempPath(), $"borstwerk-kosit-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            List<string> arguments =
            [
                "-jar", jar, "-s", Path.Combine(configuration, "scenarios.xml"),
                "-r", configuration, "-o", directory,
            ];

            foreach ((string name, byte[] content) in files)
            {
                string path = Path.Combine(directory, $"{name}.xml");
                await File.WriteAllBytesAsync(path, content, cancellationToken);
                arguments.Add(path);
            }

            // Der Rückgabewert zählt abgelehnte Dateien und ist hier keine Aussage
            // über den Lauf. Maßgeblich ist, ob zu jeder Datei ein Bericht vorliegt.
            ProcessResult run = await new ProcessRunner(NullLogger<ProcessRunner>.Instance).RunAsync(
                "java", arguments, TimeSpan.FromMinutes(3), cancellationToken: cancellationToken);

            var verdicts = new Dictionary<string, KositVerdict>(StringComparer.Ordinal);

            foreach (string name in files.Keys)
            {
                string report = Path.Combine(directory, $"{name}-report.xml");

                Assert.True(File.Exists(report), $"Kein Bericht zu {name}: {run.StandardOutput}{run.StandardError}");
                verdicts[name] = Read(XDocument.Load(report));
            }

            return verdicts;
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static KositVerdict Read(XDocument report)
    {
        string scenario = report.Descendants(Scenarios + "scenario")
            .Elements(Scenarios + "name").FirstOrDefault()?.Value ?? "keines";

        string[] Codes(string level) =>
        [
            .. report.Descendants(Report + "message")
                .Where(message => (string?)message.Attribute("level") == level)
                .Select(message => (string?)message.Attribute("code") ?? message.Value.Trim())
                .Distinct(),
        ];

        return new KositVerdict(
            scenario,
            report.Descendants(Report + "accept").Any() && !report.Descendants(Report + "reject").Any(),
            Codes("error"),
            Codes("warning"));
    }

    private static (string Jar, string Configuration) Require(string repositoryRoot)
    {
        string tools = Path.Combine(repositoryRoot, "tools", "kosit");
        string? jar = Directory.Exists(tools)
            ? Directory.GetFiles(tools, "validator-*-standalone.jar").Order(StringComparer.Ordinal).LastOrDefault()
            : null;
        string? configuration = Directory.Exists(tools)
            ? Directory.GetDirectories(tools, "xrechnung-*").Order(StringComparer.Ordinal).LastOrDefault()
            : null;

        if (jar is not null && configuration is not null)
        {
            return (jar, configuration);
        }

        const string hinweis =
            "Der KoSIT-Validator fehlt. Mit './build/fetch-validators.sh' beschaffen.";

        if (Environment.GetEnvironmentVariable("REQUIRE_EXTERNAL_VALIDATORS") == "1")
        {
            throw new InvalidOperationException("REQUIRE_EXTERNAL_VALIDATORS=1 ist gesetzt, aber " + hinweis);
        }

        Assert.Skip(hinweis);

        throw new InvalidOperationException("nicht erreichbar");
    }
}
