using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Tests.Support;
using Xunit;

namespace EInvoiceSender.Core.Tests.Pdf;

/// <summary>
/// ER-041-DET-01 – Einzelpreise mit drei und vier Nachkommastellen.
///
/// 200 Stück zu 0,335 und 400 Stück zu 1,1525: netto 67,00 und 461,00.
/// </summary>
public sealed class PrecisePriceDetectionTests : LayoutDetection
{
    [Theory]
    [InlineData("0,335", "1,1525")]
    [InlineData("0,3350", "1,1525")]
    [InlineData("0,335 €", "1,1525 EUR")]
    public async Task GenaueEinzelpreiseWerdenUngerundetGelesen(string first, string second)
    {
        InvoiceDetectionResult result = await Table(first, "67,00", second, "461,00");

        Assert.Equal([0.335m, 1.1525m], result.Lines.Select(line => line.NetUnitPrice));
        Assert.Equal([67.00m, 461.00m], result.Lines.Select(line => line.ExplicitLineTotal));
    }

    [Fact]
    public async Task GenaueEinzelpreiseStehenUngerundetImFormular()
        => Assert.Equal(
            ["0,335", "1,1525"],
            Prefilled(await Table("0,335", "67,00", "1,1525", "461,00")).Lines.Select(line => line.NetUnitPrice));

    [Fact]
    public async Task GewöhnlichePreiseBehaltenZweiStellenImFormular()
        => Assert.Equal(
            ["0,50", "1,00"],
            Prefilled(await DetectTable(
                Columns, [["1", "Schrauben", "200", "Stk.", "0,50", "100,00"], ["2", "Dübel", "400", "Stk.", "1,000", "400,00"]],
                "500,00", "95,00", "595,00")).Lines.Select(line => line.NetUnitPrice));

    [Fact]
    public async Task OhneZeilenbetragMussDieSummeStimmen()
    {
        TableColumn[] columns = Columns[..5];

        Assert.Equal(2, (await DetectTable(
            columns, [["1", "Schrauben", "200", "Stk.", "0,335"], ["2", "Dübel", "400", "Stk.", "1,1525"]],
            "528,00", "100,32", "628,32")).Lines.Count);
        Assert.Empty((await DetectTable(
            columns, [["1", "Schrauben", "200", "Stk.", "0,335"], ["2", "Dübel", "400", "Stk.", "1,1535"]],
            "528,00", "100,32", "628,32")).Lines);
    }

    /// <summary>
    /// Fünf Stellen nimmt das Formular nicht an, ein Punkt ist kein Komma, und
    /// 33,50 je 100 Stück scheitert an der Rechenprobe.
    /// </summary>
    [Theory]
    [InlineData("0,33500")]
    [InlineData("0.335")]
    [InlineData("0,3")]
    [InlineData("33,500")]
    [InlineData("0,336")]
    public async Task UnklarerPreisVerwirftDieTabelle(string price)
        => Assert.Empty((await Table(price, "67,00", "1,1525", "461,00")).Lines);

    [Fact]
    public async Task DerZeilenbetragBehältZweiNachkommastellen()
        => Assert.Empty((await Table("0,335", "67,000", "1,1525", "461,00")).Lines);

    private static readonly TableColumn[] Columns =
    [
        TableColumn.Text("Pos.", 30), TableColumn.Text("Bezeichnung", 80),
        TableColumn.Text("Menge", 220), TableColumn.Text("Einheit", 265),
        TableColumn.Money("Einzelpreis", 340, 395), TableColumn.Money("Gesamtpreis", 455, 510),
    ];

    private Task<InvoiceDetectionResult> Table(string firstPrice, string firstTotal, string secondPrice, string secondTotal)
        => DetectTable(
            Columns,
            [["1", "Schrauben", "200", "Stk.", firstPrice, firstTotal], ["2", "Dübel", "400", "Stk.", secondPrice, secondTotal]],
            "528,00", "100,32", "628,32");
}
