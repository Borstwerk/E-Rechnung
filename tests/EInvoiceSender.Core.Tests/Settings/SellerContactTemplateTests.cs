using EInvoiceSender.Core.Models;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EInvoiceSender.Core.Tests.Settings;

/// <summary>Ansprechpartner und Telefon in der Firmenvorlage (ER-040-FLD-01).</summary>
public sealed class SellerContactTemplateTests
{
    [Fact]
    public void DieVorlageFülltAnsprechpartnerUndTelefon()
    {
        var draft = new InvoiceDraft { SellerContactPhone = "0381 111111" };

        CompanyTemplateApplier.Apply(
            draft,
            new CompanyTemplate { SellerContactName = "Rechnungsstelle", SellerContactPhone = "0381 222222" });

        Assert.Equal("Rechnungsstelle", draft.SellerContactName);
        Assert.Equal(FieldOrigin.Template, draft.OriginOf(nameof(draft.SellerContactName)));
        Assert.Equal("0381 111111", draft.SellerContactPhone);
    }

    [Fact]
    public void VonHandEingetragenWirdBeidesGespeichert()
    {
        var draft = new InvoiceDraft
        {
            SellerName = "Musterbetrieb",
            SellerTaxNumber = "079/123/45678",
            SellerContactName = " Rechnungsstelle ",
            SellerContactPhone = "0381 222222",
        };

        CompanyTemplateSavePlan plan = CompanyTemplateSavePlanner.Plan(draft, new CompanyTemplate());

        Assert.True(plan.CanSave);
        Assert.Equal("Rechnungsstelle", plan.Candidate.SellerContactName);
        Assert.Equal("0381 222222", plan.Candidate.SellerContactPhone);
        Assert.Contains(nameof(draft.SellerContactName), plan.ChangedFields);
        Assert.Contains(nameof(draft.SellerContactPhone), plan.ChangedFields);
    }

    [Fact]
    public void EinAnsprechpartnerAlleinIstBereitsEineUnternehmensvorlage()
    {
        Assert.True(CompanyTemplateSavePlanner.HasCompanyData(new CompanyTemplate { SellerContactName = "A" }));
        Assert.True(CompanyTemplateSavePlanner.HasCompanyData(new CompanyTemplate { SellerContactPhone = "1" }));
    }

    [Fact]
    public async Task BeidesÜberstehtSpeichernUndLadenUndÄltereDateienBleibenLesbar()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"borstwerk-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            CancellationToken token = TestContext.Current.CancellationToken;
            var store = new JsonSettingsStore(NullLogger<JsonSettingsStore>.Instance, directory);

            await store.SaveTemplateAsync(
                new CompanyTemplate { SellerContactName = "Rechnungsstelle", SellerContactPhone = "0381 222222" },
                token);
            CompanyTemplate loaded = await store.LoadTemplateAsync(token);

            Assert.Equal("Rechnungsstelle", loaded.SellerContactName);
            Assert.Equal("0381 222222", loaded.SellerContactPhone);

            await File.WriteAllTextAsync(
                Path.Combine(directory, "firmenvorlage.json"),
                """{ "SellerName": "Vorhandene Firma", "DefaultPaymentTermDays": 14 }""",
                token);
            CompanyTemplate older = await store.LoadTemplateAsync(token);

            Assert.Equal("Vorhandene Firma", older.SellerName);
            Assert.Null(older.SellerContactName);
            Assert.Null(older.SellerContactPhone);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
