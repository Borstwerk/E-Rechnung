using EInvoiceSender.Core.Batch;
using Xunit;

namespace EInvoiceSender.Core.Tests.Batch;

/// <summary>Was beim Auswählen und Hereinziehen angenommen wird (ER-060-BAT-01).</summary>
public sealed class PdfDropTests
{
    [Fact]
    public void NurPdfsWerdenAngenommenUndDerRestWirdGenannt()
    {
        string folder = Directory.CreateTempSubdirectory("BorstWerk-Ordner.pdf").FullName;

        try
        {
            PdfDrop drop = PdfDrop.From(["b.pdf", "brief.docx", "A.PDF", folder, "bild.png", "b.pdf", "B.pdf"]);

            Assert.Equal(["b.pdf", "A.PDF"], drop.Pdfs);
            Assert.Equal(
                "Ausgelassen: 1 Ordner und 2 andere Dateien. Es werden nur PDF-Dateien angenommen.",
                drop.LeftOutText);
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void EinOrdnerMitPdfImNamenIstKeinePdf()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"BorstWerk-{Guid.NewGuid():N}.pdf");
        Directory.CreateDirectory(folder);

        try
        {
            PdfDrop drop = PdfDrop.From([folder]);

            Assert.Empty(drop.Pdfs);
            Assert.Equal(1, drop.Folders);
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void OhneAusgelasseneGibtEsKeinenHinweis()
        => Assert.Empty(PdfDrop.From(["a.pdf", "b.pdf"]).LeftOutText);

    [Fact]
    public void DarüberziehenGehtNurMitMindestensEinerPdf()
    {
        Assert.True(PdfDrop.MayContainPdf(["a.txt", "b.PDF"]));
        Assert.False(PdfDrop.MayContainPdf(["a.txt"]));
        Assert.False(PdfDrop.MayContainPdf([]));
        Assert.False(PdfDrop.MayContainPdf(null));
    }
}
