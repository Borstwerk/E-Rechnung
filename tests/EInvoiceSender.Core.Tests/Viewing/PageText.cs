using System.Text;
using EInvoiceSender.Core.Viewing;
using EInvoiceSender.Core.Zugferd;
using Xunit;

namespace EInvoiceSender.Core.Tests.Viewing;

/// <summary>Schreibt eine Rechnungsseite als Text, damit man sie im Ganzen vergleichen kann.</summary>
internal static class PageText
{
    public static InvoicePage Read(string xml) => Read(Encoding.UTF8.GetBytes(xml));

    public static InvoicePage Read(byte[] xml)
    {
        CiiInspection inspection = new CiiInvoiceReader().Inspect(xml);

        Assert.Equal(CiiStructureStatus.Cii, inspection.Status);

        return new InvoicePage(Assert.IsType<ViewedInvoice>(inspection.Invoice));
    }

    public static string Fixture(string name) => File.ReadAllText(FixturePath(name));

    public static string FixturePath(string name)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EInvoiceSender.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "tests", "EInvoiceSender.Core.Tests", "Viewing", name);
    }

    public static string Write(InvoicePage page)
    {
        var text = new StringBuilder();

        Append(text, page.Sections);
        text.Append("[Positionen]\n").Append(page.MissingLinesText).Append(page.HasLines ? "" : "\n");

        foreach (PageLine line in page.Lines)
        {
            foreach ((string label, string value) in new[]
            {
                ("Pos.", line.Number), ("Bezeichnung", line.Description), ("Menge", line.Quantity),
                ("Preis", line.Price), ("Steuer", line.Vat), ("Betrag", line.Amount),
            })
            {
                text.Append(label).Append(": ").Append(Flat(value)).Append('\n');
            }
        }

        Append(text, page.ClosingSections);
        text.Append("[Nicht gezeigt]\n");
        AppendEntries(text, page.NotShown);

        return text.ToString();
    }

    private static void Append(StringBuilder text, IEnumerable<PageSection> sections)
    {
        foreach (PageSection section in sections)
        {
            text.Append('[').Append(section.Title).Append("]\n");
            AppendEntries(text, section.Entries);
        }
    }

    private static void AppendEntries(StringBuilder text, IEnumerable<PageEntry> entries)
    {
        foreach (PageEntry entry in entries)
        {
            text.Append(entry.Label).Append(": ").Append(Flat(entry.Text)).Append('\n');
        }
    }

    private static string Flat(string text) => text.Replace("\n", " / ", StringComparison.Ordinal);
}
