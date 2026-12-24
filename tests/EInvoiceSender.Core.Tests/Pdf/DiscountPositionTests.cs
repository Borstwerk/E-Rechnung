using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-034-LIN-01 – Rabatt je Position.
///
/// Zwei Stunden zu 125,00 mit 20 % Rabatt ergeben 200,00. Der Rabatt bleibt
/// eine eigene Angabe; der Einzelpreis steht so im Entwurf wie in der PDF.
/// </summary>
public sealed class DiscountPositionTests : LayoutDetection
{
    [Theory]
    [InlineData("Rabatt", "20 %", "0 %")]
    [InlineData("Rabatt", "20%", "")]
    [InlineData("Rabatt", "20", "-")]
    [InlineData("Rabatt", "50,00 €", "0,00 €")]
    [InlineData("Rabatt", "50,00", "0,00")]
    [InlineData("Rabatt %", "20", "0")]
    [InlineData("Rabatt %", "20,00 %", "")]
    [InlineData("Rabatt in %", "20,0", "0,0")]
    [InlineData("Rabatt (%)", "20", "")]
    [InlineData("Rabatt €", "50,00", "0,00")]
    [InlineData("Rab. %", "20", "")]
    [InlineData("Nachlass", "-20 %", "")]
    [InlineData("Nachlass", "-50,00", "")]
    public async Task RabattWirdAlsBetragÜbernommen(string header, string first, string second)
    {
        InvoiceDetectionResult result = await DetectTwoLines(header, first, second);

        Assert.Equal([50.00m, 0m], result.Lines.Select(line => line.AllowanceAmount));
        Assert.Equal([125.00m, 20.00m], result.Lines.Select(line => line.NetUnitPrice));
    }

    [Theory]
    [InlineData("Rabatt", "10 %")]
    [InlineData("Rabatt", "Aktion")]
    [InlineData("Rabatt", "120 %")]
    [InlineData("Rabatt", "50,00 $")]
    [InlineData("Rabatt", "")]
    [InlineData("Rabatt %", "50,00 €")]
    [InlineData("Rabatt €", "20 %")]
    [InlineData("Rabatt $", "50,00")]
    [InlineData("Zuschlag", "20 %")]
    public async Task UnklarerRabattVerwirftDieTabelle(string header, string first)
        => Assert.Empty((await DetectTwoLines(header, first, "")).Lines);

    /// <summary>
    /// Ohne Gesamtspalte lässt sich „20“ nicht nachrechnen. Dann zählt nur,
    /// was das Zeichen selbst sagt.
    /// </summary>
    [Theory]
    [InlineData("20 %", true)]
    [InlineData("50,00 €", true)]
    [InlineData("20", false)]
    public async Task OhneGesamtspalteBrauchtDerRabattSeinZeichen(string discount, bool recognised)
    {
        InvoiceDetectionResult result = await DetectTable(
            Columns("Rabatt")[..^1],
            [["1", "Beratung", "2", "125,00", discount], ["2", "Unterlagen", "3", "20,00", ""]],
            "260,00 EUR", "49,40 EUR", "309,40 EUR");

        Assert.Equal(recognised ? [50.00m, 0m] : [], result.Lines.Select(line => line.AllowanceAmount));
    }

    /// <summary>
    /// 5 % von 0,50 sind 0,025. Programme runden den Rabatt oder den
    /// Zeilenbetrag; maßgeblich ist, was gedruckt steht.
    /// </summary>
    [Theory]
    [InlineData("0,48", "20,48 EUR", "3,89 EUR", "24,37 EUR", 0.02)]
    [InlineData("0,47", "20,47 EUR", "3,89 EUR", "24,36 EUR", 0.03)]
    public async Task RundungFolgtDemGedrucktenZeilenbetrag(
        string total, string net, string tax, string gross, double allowance)
    {
        InvoiceDetectionResult result = await DetectTable(
            Columns("Rabatt"),
            [["1", "Schraube", "1", "0,50", "5 %", total], ["2", "Unterlagen", "1", "20,00", "", "20,00"]],
            net, tax, gross);

        Assert.Equal([(decimal)allowance, 0m], result.Lines.Select(line => line.AllowanceAmount));
    }

    [Fact]
    public async Task RabattGelangtMitGrundInDieRechnung()
    {
        InvoiceDraft draft = Prefilled(await DetectTwoLines("Rabatt", "20 %", ""));

        Assert.Equal(["50,00", ""], draft.Lines.Select(line => line.AllowanceAmount));
        Assert.Equal(["Rabatt", ""], draft.Lines.Select(line => line.AllowanceReason));
        // Die Beispielrechnung nennt keine Einheit; die trägt der Anwender ein.
        foreach (InvoiceLineDraft line in draft.Lines)
        {
            line.Unit = "HUR";
        }

        Assert.Equal(260.00m, draft.TryCalculateTotals()!.TaxBasisTotal);
    }

    private Task<InvoiceDetectionResult> DetectTwoLines(string header, string first, string second)
        => DetectTable(
            Columns(header),
            [
                ["1", "Beratung", "2", "125,00", first, "200,00"],
                ["2", "Unterlagen", "3", "20,00", second, "60,00"],
            ],
            "260,00 EUR", "49,40 EUR", "309,40 EUR");

    private static TableColumn[] Columns(string discount)
        =>
        [
            TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 75),
            TableColumn.Text("Menge", 230), TableColumn.Money("Einzelpreis", 290, 340),
            TableColumn.Text(discount, 390), TableColumn.Money("Gesamtpreis", 480, 535),
        ];
}
