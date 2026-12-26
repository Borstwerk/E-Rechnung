using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.App;

/// <summary>
/// ER-060-FIX-02 – was ein Vorleseprogramm von den Auswahlfeldern und Listen
/// aus 0.6.0 erfährt. Gefunden bei der Abnahme am Windows-Rechner; hier wird
/// der Quelltext geprüft.
/// </summary>
public sealed class ScreenReaderListTests
{
    /// <summary>
    /// WPF nennt einen Eintrag so, wie er sich als Text ausgibt. Ohne eigenen
    /// Text wären das Typname und alle Felder.
    /// </summary>
    [Theory]
    [InlineData("HeadingRowChoice", "Text;")]
    [InlineData("ColumnRoleChoice", "Text;")]
    [InlineData("HeadingViewModel", "Text;")]
    [InlineData("BatchRow", "$\"{Name}, {StateText}\";")]
    [InlineData("TableLayoutRow", "Headings;")]
    public void EinträgeGebenSichMitIhremSichtbarenTextAus(string type, string text)
        => Assert.Contains(
            "public override string ToString() => " + text, Declaration(type), StringComparison.Ordinal);

    /// <summary>
    /// WPF merkt sich den Eintrag für Vorleseprogramme je gleichem Wert. Wird
    /// die Liste neu gefüllt, hinge ein gleich gebliebener Record an der alten
    /// Zeile: Ihr Knopf wäre zu sehen, aber nicht mehr zu erreichen.
    /// </summary>
    [Theory]
    [InlineData("BatchRow")]
    [InlineData("TableLayoutRow")]
    public void ZeilenNeuGefüllterListenGleichenNurSichSelbst(string type)
        => Assert.StartsWith("sealed class " + type + "(", Declaration(type), StringComparison.Ordinal);

    [Fact]
    public void GelesenePositionGibtSichMitNummerUndNameAus()
        => Assert.Equal(
            "2. Papier",
            new TablePosition(2, "Papier", "3", "Stück", "10,00", string.Empty, "19 %", "30,00").ToString());

    /// <summary>Die Deklaration ab „sealed“ bis zum Ende des Typs.</summary>
    private static string Declaration(string type)
    {
        string source = ProjectFiles.With(".cs")
            .Where(path => path.Contains("EInvoiceSender.App", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .Single(text => Start(text, type) >= 0);
        string body = source[Start(source, type)..];
        int end = body.IndexOf("\n}", StringComparison.Ordinal);

        return end < 0 ? body : body[..end];
    }

    private static int Start(string source, string type)
    {
        string[] kinds = ["sealed record ", "sealed class ", "sealed partial class "];

        return kinds.Select(kind => source.IndexOf(kind + type + "(", StringComparison.Ordinal)).Max();
    }
}
