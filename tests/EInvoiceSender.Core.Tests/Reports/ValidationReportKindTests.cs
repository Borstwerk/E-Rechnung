using System.Text;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Reports;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Tests.Models;
using EInvoiceSender.Core.Validation;
using Xunit;

namespace EInvoiceSender.Core.Tests.Reports;

/// <summary>Der Prüfbericht nennt Art, Verweis und Zahlrichtung (ER-050-TYP-01).</summary>
public sealed class ValidationReportKindTests
{
    [Fact]
    public void EinStornoStehtMitVerweisUndErstattungImBericht()
    {
        Invoice invoice = InvoiceWordingTests.Create(InvoiceKind.Cancellation, -1);

        string text = Text(invoice);
        Assert.Contains("Art:               Storno oder Teilkorrektur", text, StringComparison.Ordinal);
        Assert.Contains("Korrektur zu Rechnung RE-1 vom 01.12.2026", text, StringComparison.Ordinal);
        Assert.Contains("Der Kunde bekommt 119,00 EUR zurück.", text, StringComparison.Ordinal);

        string json = Json(invoice);
        Assert.Contains("\"art\": \"Storno oder Teilkorrektur\"", json, StringComparison.Ordinal);
        Assert.Contains("\"bezug\": \"Korrektur zu Rechnung RE-1 vom 01.12.2026\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void EineGewöhnlicheRechnungHatKeinenBezug()
    {
        Invoice invoice = InvoiceWordingTests.Create(InvoiceKind.Invoice, 1);

        string text = Text(invoice);
        Assert.Contains("Art:               Rechnung", text, StringComparison.Ordinal);
        Assert.Contains("Der Kunde zahlt 119,00 EUR.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Bezug:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("bezug", Json(invoice), StringComparison.Ordinal);
    }

    /// <summary>ER-050-PAY-01: Der Bericht nennt dieselben Zeilen wie die E-Rechnung.</summary>
    [Fact]
    public void AnzahlungenStehenMitAufteilungImBericht()
    {
        Invoice invoice = InvoiceWordingTests.Create(InvoiceKind.Invoice, 1) with
        {
            PaidAmount = 59.50m,
            Prepayments = [new Prepayment(50m, 19m, 9.50m, "AR-1")],
        };

        const string Line = "Rechnung AR-1: netto 50,00 EUR, 19 % USt. 9,50 EUR, brutto 59,50 EUR";
        Assert.Contains(Line, Text(invoice), StringComparison.Ordinal);
        Assert.Contains(Line, Json(invoice), StringComparison.Ordinal);
        Assert.Contains("Der Kunde zahlt 59,50 EUR.", Text(invoice), StringComparison.Ordinal);
        Assert.DoesNotContain(
            "anzahlungen", Json(InvoiceWordingTests.Create(InvoiceKind.Invoice, 1)), StringComparison.Ordinal);
    }

    private static string Text(Invoice invoice)
        => Encoding.UTF8.GetString(ValidationReportWriter.ToText(
            Request(invoice), Stored, "abc", Empty, DateTimeOffset.UnixEpoch, "EN 16931", "profil", []));

    private static string Json(Invoice invoice)
        => Encoding.UTF8.GetString(ValidationReportWriter.ToJson(
            Request(invoice), Stored, "abc", Empty, DateTimeOffset.UnixEpoch, "EN 16931", "profil", []));

    private static StoredFile Stored { get; } = new("ergebnis.pdf", "abc", 1);

    private static ValidationReport Empty { get; } = new ValidationReportBuilder().Build();

    private static CreateEInvoiceRequest Request(Invoice invoice)
        => new("rechnung.pdf", invoice, ContentMatchConfirmed: true, OutputDirectory: "ausgabe");
}
