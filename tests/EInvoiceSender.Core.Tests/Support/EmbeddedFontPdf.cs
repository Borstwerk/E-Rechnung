using System.Buffers.Binary;
using System.Text;

namespace EInvoiceSender.Core.Tests.Support;

/// <summary>
/// Baut eine PDF, deren Text eine eingebettete CID-Schrift mit
/// <c>/CIDSet</c> benutzt – so, wie Ghostscript und verwandte PDF-Drucker sie
/// schreiben.
///
/// <c>/CIDSet</c> zählt auf, welche Zeichen in der eingebetteten Schrift
/// stecken. Die Angabe ist freiwillig; steht sie da, muss sie nach
/// ISO 19005-3, Abschnitt 6.2.11.4.2, vollständig sein. Hier fehlt darin
/// absichtlich das letzte Zeichen.
///
/// Die Schrift ist von Hand gebaut und besteht aus Kästchen. Damit bleibt die
/// Regel aus <see cref="TestPdfFactory"/> gewahrt: keine fremde Schriftdatei,
/// deren Lizenz mitzuführen wäre.
/// </summary>
public static class EmbeddedFontPdf
{
    /// <summary>Zeichen 0 und 1 sind gemeldet, Zeichen 2 fehlt.</summary>
    private static readonly byte[] IncompleteCidSet = [0b1100_0000];

    /// <summary>
    /// Erzeugt die PDF mit unvollständiger Zeichenliste.
    /// </summary>
    /// <param name="inlineDescriptor">
    /// Legt Schrift und Schriftbeschreibung unmittelbar ineinander, statt sie
    /// als eigene Objekte zu führen.
    /// </param>
    public static byte[] CreateWithIncompleteCidSet(bool inlineDescriptor = false)
    {
        const string descriptor =
            "<< /Type /FontDescriptor /FontName /ABCDEF+Kasten /Flags 4 "
            + "/FontBBox [0 0 500 700] /ItalicAngle 0 /Ascent 700 /Descent 0 "
            + "/CapHeight 700 /StemV 80 /FontFile2 6 0 R /CIDSet 7 0 R >>";

        string descendant =
            "<< /Type /Font /Subtype /CIDFontType2 /BaseFont /ABCDEF+Kasten "
            + "/CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> "
            + "/CIDToGIDMap /Identity /DW 600 /W [0 [600 600 600]] "
            + $"/FontDescriptor {(inlineDescriptor ? descriptor : "9 0 R")} >>";

        byte[] font = BuildFont();

        List<byte[]> objects =
        [
            TestPdfFactory.Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
            TestPdfFactory.Ascii("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            TestPdfFactory.Ascii(
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] "
                + "/Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>"),
            TestPdfFactory.Stream(
                string.Empty, TestPdfFactory.Ascii("BT /F1 24 Tf 72 700 Td <00010002> Tj ET")),
            TestPdfFactory.Ascii(
                "<< /Type /Font /Subtype /Type0 /BaseFont /ABCDEF+Kasten /Encoding /Identity-H "
                + $"/DescendantFonts [{(inlineDescriptor ? descendant : "8 0 R")}] >>"),
            TestPdfFactory.Stream($"/Length1 {font.Length}", font),
            TestPdfFactory.Stream(string.Empty, IncompleteCidSet),
        ];

        if (!inlineDescriptor)
        {
            objects.Add(TestPdfFactory.Ascii(descendant));
            objects.Add(TestPdfFactory.Ascii(descriptor));
        }

        return TestPdfFactory.Assemble(objects);
    }

    /// <summary>
    /// Baut eine TrueType-Schrift mit drei Zeichen: dem leeren Pflichtzeichen
    /// und zwei Kästchen. Enthalten sind nur die Tabellen, die eine
    /// eingebettete Schrift braucht.
    /// </summary>
    private static byte[] BuildFont()
    {
        byte[] box = Words(
            1, 0, 0, 500, 700, // eine Kontur und ihr Rahmen
            3, 0,              // letzter Punkt, keine Anweisungen
            0x0101, 0x0101,    // vier Punkte auf der Kontur
            0, 500, 0, -500,   // Schritte in x
            0, 0, 700, 0,      // Schritte in y
            0);                // auffüllen auf ein Vielfaches von vier Byte

        (string Tag, byte[] Data)[] tables =
        [
            ("glyf", [.. box, .. box]),
            ("head", Words(
                1, 0, 1, 0, 0, 0, 0x5F0F, 0x3CF5, 0, 1000,
                0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 500, 700, 0, 8, 2, 0, 0)),
            ("hhea", Words(1, 0, 700, 0, 0, 600, 0, 100, 500, 1, 0, 0, 0, 0, 0, 0, 0, 3)),
            ("hmtx", Words(600, 0, 600, 0, 600, 0)),
            ("loca", Words(0, 0, box.Length / 2, box.Length)),
            ("maxp", Words(1, 0, 3, 4, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0)),
        ];

        const int headerLength = 12;
        const int entryLength = 16;

        // Sechs Tabellen: Suchhilfen nach der Vorschrift für sfnt-Schriften.
        var directory = new List<byte>(Words(1, 0, tables.Length, 64, 2, 32));
        var body = new List<byte>();
        int bodyStart = headerLength + (tables.Length * entryLength);

        foreach ((string tag, byte[] data) in tables)
        {
            directory.AddRange(Encoding.ASCII.GetBytes(tag));
            directory.AddRange(LongWord(Checksum(data)));
            directory.AddRange(LongWord((uint)(bodyStart + body.Count)));
            directory.AddRange(LongWord((uint)data.Length));

            body.AddRange(data);

            while (body.Count % 4 != 0)
            {
                body.Add(0);
            }
        }

        return [.. directory, .. body];
    }

    private static byte[] Words(params int[] values)
    {
        byte[] result = new byte[values.Length * 2];

        for (int i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(
                result.AsSpan(i * 2), unchecked((ushort)values[i]));
        }

        return result;
    }

    private static byte[] LongWord(uint value)
    {
        byte[] result = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(result, value);

        return result;
    }

    private static uint Checksum(byte[] data)
    {
        uint sum = 0;

        for (int i = 0; i < data.Length; i++)
        {
            sum = unchecked(sum + ((uint)data[i] << (24 - (8 * (i % 4)))));
        }

        return sum;
    }
}
