namespace EInvoiceSender.Core.Tests.Support;

/// <summary>
/// Baut eine synthetische Rechnung im Aufbau älterer Lexware-Vorlagen.
///
/// Vier Eigenheiten unterscheiden sie von den übrigen Testseiten:
///
/// * Die Menge steht samt Einheit **vor** der Beschreibung, und die
///   Beschreibungsspalte heißt schlicht „Text“.
/// * Unter „Einzelpreis“ und „Gesamtpreis“ steht eine zweite Kopfzeile mit
///   der Währung.
/// * Das Anschriftfeld beginnt mit der Anrede „Firma“ und nennt nach dem
///   Firmennamen eine Ansprechperson.
/// * Das Rechnungsdatum ist nur mit „Datum:“ beschriftet.
///
/// Nur die Anordnung folgt der Vorlage. Namen, Nummern und Beträge sind
/// erfunden; die eingereichte Kundendatei liegt nicht im Repository.
/// </summary>
public sealed class OfficeInvoicePdf
{
    /// <summary>Die Zeilen des Anschriftfelds oberhalb der Straße.</summary>
    public IReadOnlyList<string> Recipient { get; init; } =
        ["Firma", "Muster Technik GmbH", "Frau Beispiel"];

    /// <summary>Der rechte Informationsblock aus Beschriftung und Wert.</summary>
    public IReadOnlyList<(string Label, string Value)> Details { get; init; } =
    [
        ("Seite:", "1"),
        ("Kunden Nr.:", "20200"),
        ("Bearbeiter:", "Mitarbeiter"),
        ("Lieferdatum:", "11.08.2026"),
        ("Datum:", "12.08.2026"),
    ];

    /// <summary>Beschriftung der Beschreibungsspalte.</summary>
    public string DescriptionHeader { get; init; } = "Text";

    /// <summary>Die zweite Kopfzeile. Leer heißt: Es gibt keine.</summary>
    public IReadOnlyList<PositionedPdfText> SecondHeaderRow { get; init; } =
        [new("EUR", 437, 350), new("EUR", 505, 350)];

    /// <summary>Weitere Textstücke an freien Stellen.</summary>
    public IReadOnlyList<PositionedPdfText> Additional { get; init; } = [];

    /// <summary>Gesamtpreis der ersten Position, wie er gedruckt steht.</summary>
    public string FirstLineTotal { get; init; } = "240,00";

    /// <summary>Die Mengeneinheit der ersten Position.</summary>
    public string FirstUnit { get; init; } = "Stück";

    /// <summary>Die Überschrift der Rechnung.</summary>
    public string Heading { get; init; } = "Rechnung Nr. 5012";

    /// <summary>
    /// Druckt jeden Text ein zweites Mal, um so viele Punkte nach rechts
    /// versetzt. Manche Druckertreiber erzeugen so Fettschrift.
    /// </summary>
    public double? SecondPrintOffset { get; init; }

    /// <summary>Setzt die Seite zusammen.</summary>
    public byte[] Create()
    {
        var fragments = new List<PositionedPdfText>();
        double top = 154;

        foreach (string line in Recipient)
        {
            fragments.Add(new PositionedPdfText(line, 60, top));
            top += 10;
        }

        fragments.Add(new PositionedPdfText("Beispielweg 7", 60, top));
        fragments.Add(new PositionedPdfText("18055 Rostock", 60, top + 20));

        top = 234;

        foreach ((string label, string value) in Details)
        {
            fragments.Add(new PositionedPdfText(label, 376, top));
            fragments.Add(new PositionedPdfText(value, 470, top));
            top += 10;
        }

        fragments.Add(new PositionedPdfText(Heading, 60, 294));

        fragments.AddRange(
        [
            new("Pos", 59, 339), new("Menge", 114, 339), new(DescriptionHeader, 184, 339),
            new("Einzelpreis", 424, 339), new("Gesamtpreis", 487, 339),
        ]);
        fragments.AddRange(SecondHeaderRow);
        fragments.AddRange(
        [
            new("1", 72, 364), new("2,00", 106, 364), new(FirstUnit, 132, 364),
            new("Netzwerkkabel Kategorie 7", 184, 364),
            new("120,00", 440, 364), new(FirstLineTotal, 517, 364),

            new("2", 72, 379), new("1,00", 106, 379), new("Stück", 132, 379),
            new("Tastatur mit Zubehör", 184, 379),
            new("60,00", 446, 379), new("60,00", 523, 379),

            new("Gesamt Netto", 62, 394), new("300,00", 517, 394),
            new("zzgl. 19,00 % USt. auf", 62, 409), new("300,00", 440, 409), new("57,00", 523, 409),
            new("Gesamtbetrag", 62, 434), new("357,00", 517, 434),
            new("Lieferung per Paketversand", 57, 474),
        ]);
        fragments.AddRange(Additional);

        if (SecondPrintOffset is { } offset)
        {
            fragments = [.. fragments.SelectMany(text => new[] { text, text with { Left = text.Left + offset } })];
        }

        return TextPdfBuilder.CreatePositioned(fragments);
    }
}
