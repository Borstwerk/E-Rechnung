using System.Text;
using EInvoiceSender.Core.Mail;
using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using Xunit;

namespace EInvoiceSender.Core.Tests;

/// <summary>
/// Prüft die Erzeugung des E-Mail-Entwurfs.
///
/// Die Kopfzeilen sind hier keine Kosmetik: <c>X-Unsent</c> entscheidet
/// darüber, ob Outlook die Datei als Entwurf oder als empfangene Nachricht
/// öffnet, und eine gesetzte <c>Message-ID</c> verhindert das wiederholte
/// Öffnen. Beides wird deshalb ausdrücklich geprüft.
/// </summary>
public sealed class EmlDraftServiceTests : IDisposable
{
    private readonly string _directory;
    private readonly EmlDraftService _service;

    public EmlDraftServiceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"eml-test-{Guid.NewGuid():N}");
        _service = new EmlDraftService(NullLogger<EmlDraftService>.Instance, _directory);
    }

    [Fact]
    public async Task EntwurfEnthältEmpfängerBetreffTextUndAnhang()
    {
        EmailDraft draft = BuildDraft();

        EmailDraftResult result = await _service.CreateDraftAsync(
            draft, TestContext.Current.CancellationToken);

        Assert.True(result.Succeeded, result.Message);
        Assert.NotNull(result.DraftFilePath);
        Assert.True(File.Exists(result.DraftFilePath));
        Assert.EndsWith(".eml", result.DraftFilePath, StringComparison.Ordinal);

        MimeMessage message = await MimeMessage.LoadAsync(
            result.DraftFilePath, TestContext.Current.CancellationToken);

        Assert.Equal("Rechnung RE-2026-0001", message.Subject);
        Assert.Contains(
            message.To.Mailboxes,
            m => m.Address == "einkauf@example.invalid");
        Assert.Contains(
            message.From.Mailboxes,
            m => m.Address == "rechnung@example.invalid");

        Assert.Contains("Sehr geehrte", message.TextBody, StringComparison.Ordinal);

        MimePart attachment = Assert.Single(message.Attachments.OfType<MimePart>());
        Assert.Equal("RE-2026-0001_Beispielkunde_ZUGFeRD.pdf", attachment.FileName);
        Assert.Equal("application/pdf", attachment.ContentType.MimeType);
    }

    /// <summary>
    /// ER-040-MAIL-01: Ein XRechnung-Entwurf trägt nur die XML, Byte für Byte.
    /// Behörden weisen Nachrichten mit weiteren Anhängen zurück.
    /// </summary>
    [Fact]
    public async Task EineXRechnungIstDerEinzigeAnhangUndBleibtUnverändert()
    {
        byte[] xml = Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<a>Größe\n</a>");

        EmailDraftResult result = await _service.CreateDraftAsync(
            BuildDraft() with
            {
                Attachments = [EmailAttachment.ForInvoice(EInvoiceFormat.XRechnung, "RE-1_Amt_XRechnung.xml", xml)],
            },
            TestContext.Current.CancellationToken);

        MimeMessage message = await MimeMessage.LoadAsync(
            result.DraftFilePath!, TestContext.Current.CancellationToken);
        MimePart attachment = Assert.IsType<MimePart>(Assert.Single(message.Attachments));

        Assert.Equal("RE-1_Amt_XRechnung.xml", attachment.FileName);
        Assert.Equal("application/xml", attachment.ContentType.MimeType);

        using var content = new MemoryStream();
        await attachment.Content!.DecodeToAsync(content, TestContext.Current.CancellationToken);
        Assert.Equal(xml, content.ToArray());

        Assert.Equal(
            "application/pdf", EmailAttachment.ForInvoice(EInvoiceFormat.Zugferd, "a.pdf", xml).MimeType);
    }

    [Fact]
    public async Task EntwurfTrägtDenKennsatzXUnsent()
    {
        EmailDraftResult result = await _service.CreateDraftAsync(
            BuildDraft(), TestContext.Current.CancellationToken);

        string raw = await File.ReadAllTextAsync(
            result.DraftFilePath!, TestContext.Current.CancellationToken);

        Assert.Contains("X-Unsent: 1", raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EntwurfEnthältKeineMessageId()
    {
        EmailDraftResult result = await _service.CreateDraftAsync(
            BuildDraft(), TestContext.Current.CancellationToken);

        string raw = await File.ReadAllTextAsync(
            result.DraftFilePath!, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("Message-Id:", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NachrichtentextIstReinerTextOhneHtml()
    {
        // Für das neue Outlook ist ein Verlust von Anhängen bei HTML-Körpern
        // berichtet worden. Der Entwurf muss deshalb reiner Text bleiben.
        EmailDraftResult result = await _service.CreateDraftAsync(
            BuildDraft(), TestContext.Current.CancellationToken);

        MimeMessage message = await MimeMessage.LoadAsync(
            result.DraftFilePath!, TestContext.Current.CancellationToken);

        Assert.Null(message.HtmlBody);
        Assert.NotNull(message.TextBody);
    }

    [Fact]
    public async Task UmlauteBleibenErhalten()
    {
        EmailDraft draft = BuildDraft() with
        {
            Subject = "Rechnung für Müller & Söhne – Grüße",
            Body = "Sehr geehrte Damen und Herren,\n\nanbei die Rechnung über 1.190,00 €.\n",
        };

        EmailDraftResult result = await _service.CreateDraftAsync(
            draft, TestContext.Current.CancellationToken);

        MimeMessage message = await MimeMessage.LoadAsync(
            result.DraftFilePath!, TestContext.Current.CancellationToken);

        Assert.Equal(draft.Subject, message.Subject);
        Assert.Contains("Müller & Söhne", message.Subject, StringComparison.Ordinal);
        Assert.Contains("1.190,00 €", message.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OhneEmpfängerWirdKeinEntwurfErzeugtAberEinRückfallwegGeliefert()
    {
        EmailDraft draft = BuildDraft() with { To = [] };

        EmailDraftResult result = await _service.CreateDraftAsync(
            draft, TestContext.Current.CancellationToken);

        Assert.False(result.Succeeded);
        Assert.Null(result.DraftFilePath);
        Assert.NotNull(result.FallbackUri);

        // Die Meldung muss dem Anwender einen Weg nennen.
        Assert.Contains("Ausgabeordner", result.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// ER-072-MAIL-01: Mit Umlaut im Rechnernamen oder einem Namen vor der
    /// Adresse brach der Entwurf mit einer unbehandelten Ausnahme ab.
    /// </summary>
    [Theory]
    [InlineData("kunde@köln.example", "kunde@xn--kln-sna.example", "")]
    [InlineData("kunde@xn--kln-sna.example", "kunde@xn--kln-sna.example", "")]
    [InlineData("kunde@localhost", "kunde@localhost", "")]
    [InlineData("Kunde <kunde@beispiel.example>", "kunde@beispiel.example", "Kunde")]
    [InlineData("Kunde <kunde@beispiel.example", "kunde@beispiel.example", "Kunde")]
    [InlineData("\"Müller, Söhne\" <kunde@beispiel.example>", "kunde@beispiel.example", "Müller, Söhne")]
    [InlineData("  kunde@beispiel.example ", "kunde@beispiel.example", "")]
    [InlineData("vor.nach+re@post.beispiel.example", "vor.nach+re@post.beispiel.example", "")]
    public async Task GültigeAdressenErgebenEinenEntwurf(string input, string address, string name)
    {
        EmailDraftResult result = await _service.CreateDraftAsync(
            BuildDraft() with { To = [input] }, TestContext.Current.CancellationToken);

        Assert.True(result.Succeeded, result.Message);

        string raw = await File.ReadAllTextAsync(
            result.DraftFilePath!, TestContext.Current.CancellationToken);
        Assert.Contains(address, raw, StringComparison.Ordinal);

        MimeMessage message = await MimeMessage.LoadAsync(
            result.DraftFilePath!, TestContext.Current.CancellationToken);
        Assert.Equal(name, Assert.Single(message.To.Mailboxes).Name ?? string.Empty);

        Assert.StartsWith("mailto:" + address.Replace("+", "%2B", StringComparison.Ordinal) + "?",
            result.FallbackUri!.OriginalString, StringComparison.Ordinal);
    }

    /// <summary>
    /// Kein Entwurf und kein Rückfallweg: Der Anwender soll die Adresse
    /// berichtigen, statt eine Nachricht ohne Anhang vor sich zu haben.
    /// </summary>
    [Theory]
    [InlineData("kunde")]
    [InlineData("kunde@")]
    [InlineData("@beispiel.example")]
    [InlineData("kunde@beispiel .example")]
    [InlineData("kunde@beispiel..example")]
    [InlineData("kunde@-.example")]
    [InlineData("a@beispiel.example, b@beispiel.example")]
    [InlineData("a@beispiel.example; b@beispiel.example")]
    [InlineData("a@beispiel.example b@beispiel.example")]
    public async Task UngültigeAdressenWerdenBenanntStattAbzubrechen(string input)
    {
        EmailDraftResult result = await _service.CreateDraftAsync(
            BuildDraft() with { To = [input] }, TestContext.Current.CancellationToken);

        Assert.False(result.Succeeded);
        Assert.Null(result.DraftFilePath);
        Assert.Null(result.FallbackUri);
        Assert.Contains($"„{input}“", result.Message, StringComparison.Ordinal);
        Assert.Contains("genau eine", result.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(_directory));
    }

    [Fact]
    public void MailtoVerweisEnthältBetreffUndTextAberKeinenAnhang()
    {
        Uri uri = _service.BuildMailtoUri(BuildDraft());

        Assert.Equal("mailto", uri.Scheme);
        Assert.Contains("einkauf@example.invalid", uri.OriginalString, StringComparison.Ordinal);
        Assert.Contains("subject=", uri.OriginalString, StringComparison.Ordinal);
        Assert.Contains("body=", uri.OriginalString, StringComparison.Ordinal);

        // RFC 6068 kennt keinen Anhangsparameter.
        Assert.DoesNotContain("attach", uri.OriginalString, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MailtoVerweisMaskiertSonderzeichen()
    {
        EmailDraft draft = BuildDraft() with
        {
            Subject = "Rechnung & Mahnung? Ja!",
            Body = "Zeile 1\nZeile 2 mit ü",
        };

        Uri uri = _service.BuildMailtoUri(draft);

        // Ein unmaskiertes & würde den Verweis zerreißen.
        Assert.DoesNotContain("Rechnung & Mahnung", uri.OriginalString, StringComparison.Ordinal);
        Assert.Contains("%26", uri.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MehrereEntwürfeÜberschreibenSichNicht()
    {
        EmailDraftResult first = await _service.CreateDraftAsync(
            BuildDraft(), TestContext.Current.CancellationToken);

        await Task.Delay(1100, TestContext.Current.CancellationToken);

        EmailDraftResult second = await _service.CreateDraftAsync(
            BuildDraft(), TestContext.Current.CancellationToken);

        Assert.NotEqual(first.DraftFilePath, second.DraftFilePath);
        Assert.True(File.Exists(first.DraftFilePath!));
        Assert.True(File.Exists(second.DraftFilePath!));
    }

    [Fact]
    public async Task EsBleibtKeineTemporäreDateiZurück()
    {
        await _service.CreateDraftAsync(BuildDraft(), TestContext.Current.CancellationToken);

        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    private static EmailDraft BuildDraft()
        => new(
            From: "rechnung@example.invalid",
            FromDisplayName: "Musterbetrieb Beispiel GmbH",
            To: ["einkauf@example.invalid"],
            Subject: "Rechnung RE-2026-0001",
            Body: "Sehr geehrte Damen und Herren,\n\nanbei erhalten Sie die Rechnung.\n",
            Attachments:
            [
                new EmailAttachment(
                    "RE-2026-0001_Beispielkunde_ZUGFeRD.pdf",
                    "application/pdf",
                    Encoding.ASCII.GetBytes("%PDF-1.7 Testinhalt")),
            ]);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // Aufräumen darf einen Testlauf nicht scheitern lassen.
        }
    }
}
