using EInvoiceSender.Core.Zugferd;

namespace EInvoiceSender.Core.Viewing;

/// <summary>
/// Eine beschriftete Angabe auf der Rechnungsseite.
///
/// Wie <see cref="PageSection"/> und <see cref="PageLine"/> bewusst kein Record
/// und mit eigenem Text (ER-070-FIX-02): WPF merkt sich Zeilen für
/// Vorleseprogramme je gleichem Wert und nennt sie so, wie sie sich als Text
/// ausgeben.
/// </summary>
public sealed class PageEntry(string label, string text)
{
    public string Label { get; } = label;

    public string Text { get; } = text;

    public override string ToString() => $"{Label}: {Text}";
}

/// <summary>Ein Abschnitt der Rechnungsseite, etwa „Empfänger“.</summary>
public sealed class PageSection(string title, IReadOnlyList<PageEntry> entries)
{
    public string Title { get; } = title;

    public IReadOnlyList<PageEntry> Entries { get; } = entries;

    public override string ToString() => Title;
}

/// <summary>Eine Zeile der Positionstabelle.</summary>
public sealed class PageLine(
    string number, string description, string quantity, string price, string vat, string amount)
{
    public string Number { get; } = number;

    public string Description { get; } = description;

    public string Quantity { get; } = quantity;

    public string Price { get; } = price;

    public string Vat { get; } = vat;

    public string Amount { get; } = amount;

    /// <summary>Nummer und Name; der Rest der Bezeichnung steht in der Zelle.</summary>
    public override string ToString() => $"{Number}. {Description.Split('\n')[0]}";
}

/// <summary>
/// Die Rechnung, wie man sie kennt (ER-070-LES-01): Aus den gelesenen Angaben
/// werden fertige deutsche Texte in der gewohnten Reihenfolge.
///
/// Übliche Angaben, die fehlen, stehen mit einem Strich da. Seltene erscheinen
/// nur, wenn es sie gibt. Alles, was hier keinen Platz hat, landet unter
/// <see cref="NotShown"/>; das gilt auch für eine Nummer der Norm, die jemand im
/// Leser ergänzt und hier vergisst.
/// </summary>
public sealed class InvoicePage
{
    private const string Missing = "–";
    private const int MaximumNotShown = 200;

    private readonly HashSet<ViewedValue> _shown = new(ReferenceEqualityComparer.Instance);
    private readonly ViewedInvoice _invoice;
    private readonly string? _currency;

    public InvoicePage(ViewedInvoice invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        _invoice = invoice;
        _currency = invoice.Document.First("BT-5");

        Sections = [.. BuildSections().Where(section => section.Entries.Count > 0)];
        Lines = [.. invoice.Lines.Select(BuildLine)];
        ClosingSections = [.. BuildClosingSections().Where(section => section.Entries.Count > 0)];
        NotShown = BuildNotShown();
    }

    /// <summary>Alles über den Positionen: Kopf und Beteiligte.</summary>
    public IReadOnlyList<PageSection> Sections { get; }

    public IReadOnlyList<PageLine> Lines { get; }

    /// <summary>Alles unter den Positionen: Rabatte, Steuer, Summen, Zahlung.</summary>
    public IReadOnlyList<PageSection> ClosingSections { get; }

    /// <summary>Angaben der Datei, die auf dieser Seite nicht stehen, mit ihrer Stelle.</summary>
    public IReadOnlyList<PageEntry> NotShown { get; }

    /// <summary>Trägt die Datei Positionen?</summary>
    public bool HasLines => Lines.Count > 0;

    /// <summary>Warum keine Positionen dastehen, oder leer.</summary>
    public string MissingLinesText
    {
        get
        {
            if (HasLines)
            {
                return string.Empty;
            }

            string? profile = _invoice.Document.First("BT-24");

            return profile is not null && CiiConstants.HasNoLines(profile)
                ? $"Das Profil {CiiConstants.DescribeProfile(profile)} enthält keine Positionen. Sie stehen nur "
                  + "in der sichtbaren Rechnung."
                : "In der Datei stehen keine Positionen.";
        }
    }

    private IEnumerable<PageSection> BuildSections()
    {
        ViewedGroup d = _invoice.Document;

        yield return new("Rechnung",
        [
            .. Always(d, "Rechnungsnummer", "BT-1"),
            .. Always(d, "Rechnungsdatum", "BT-2", ViewedText.Date),
            .. Always(d, "Art der Rechnung", "BT-3", ViewedText.InvoiceType),
            .. Always(d, "Lieferdatum", "BT-72", ViewedText.Date),
            .. Optional(d, "Leistungszeitraum von", "BT-73", ViewedText.Date),
            .. Optional(d, "Leistungszeitraum bis", "BT-74", ViewedText.Date),
            .. Optional(d, "Steuerdatum", "BT-7", ViewedText.Date),
            .. Optional(d, "Steuerdatum richtet sich nach", "BT-8", ViewedText.TaxDateCode),
            .. Optional(d, "Käuferreferenz oder Leitweg-ID", "BT-10"),
            .. Optional(d, "Bestellnummer", "BT-13"),
            .. Optional(d, "Auftragsnummer", "BT-14"),
            .. Optional(d, "Vertragsnummer", "BT-12"),
            .. Optional(d, "Projekt", "BT-11"),
            .. Optional(d, "Wareneingang", "BT-15"),
            .. Optional(d, "Lieferschein", "BT-16"),
            .. Optional(d, "Ausschreibung oder Los", "BT-17"),
            .. Optional(d, "Gegenstand der Rechnung", "BT-18"),
            .. Optional(d, "Buchungsreferenz des Käufers", "BT-19"),
            .. _invoice.PrecedingInvoices.SelectMany(item => Joined(
                item, "Frühere Rechnung", " vom ", ("BT-25", Text), ("BT-26", ViewedText.Date))),
        ]);

        yield return new("Rechnungssteller",
        [
            .. Always(d, "Name", "BT-27"),
            .. Optional(d, "Handelsname", "BT-28"),
            .. Address(d, true, "BT-35", "BT-36", "BT-162", "BT-38", "BT-37", "BT-39", "BT-40"),
            .. Optional(d, "USt-IdNr.", "BT-31"),
            .. Optional(d, "Steuernummer", "BT-32"),
            .. Optional(d, "Registernummer", "BT-30"),
            .. Optional(d, "Verkäuferkennung", "BT-29"),
            .. Optional(d, "Rechtliche Angaben", "BT-33"),
            .. Optional(d, "Ansprechpartner", "BT-41"),
            .. Optional(d, "Telefon", "BT-42"),
            .. Optional(d, "E-Mail", "BT-43"),
            .. Optional(d, "Elektronische Adresse", "BT-34"),
        ]);

        yield return new("Empfänger",
        [
            .. Always(d, "Name", "BT-44"),
            .. Optional(d, "Handelsname", "BT-45"),
            .. Address(d, true, "BT-50", "BT-51", "BT-163", "BT-53", "BT-52", "BT-54", "BT-55"),
            .. Optional(d, "USt-IdNr.", "BT-48"),
            .. Optional(d, "Registernummer", "BT-47"),
            .. Optional(d, "Käuferkennung", "BT-46"),
            .. Optional(d, "Ansprechpartner", "BT-56"),
            .. Optional(d, "Telefon", "BT-57"),
            .. Optional(d, "E-Mail", "BT-58"),
            .. Optional(d, "Elektronische Adresse", "BT-49"),
        ]);

        yield return new("Lieferung an",
        [
            .. Optional(d, "Name", "BT-70"),
            .. Optional(d, "Kennung des Lieferorts", "BT-71"),
            .. Address(d, false, "BT-75", "BT-76", "BT-165", "BT-78", "BT-77", "BT-79", "BT-80"),
        ]);

        yield return new("Zahlungsempfänger",
        [
            .. Optional(d, "Name", "BT-59"),
            .. Optional(d, "Kennung", "BT-60"),
            .. Optional(d, "Registernummer", "BT-61"),
        ]);

        yield return new("Steuervertreter",
        [
            .. Optional(d, "Name", "BT-62"),
            .. Optional(d, "USt-IdNr.", "BT-63"),
            .. Address(d, false, "BT-64", "BT-65", "BT-164", "BT-67", "BT-66", "BT-68", "BT-69"),
        ]);
    }

    private IEnumerable<PageSection> BuildClosingSections()
    {
        ViewedGroup d = _invoice.Document;

        yield return new("Rabatte und Zuschläge", [.. _invoice.Charges.Select(item => Charge(item))]);

        yield return new("Steuer", [.. _invoice.Taxes.SelectMany(Tax)]);

        yield return new("Summen",
        [
            .. Always(d, "Summe der Positionen", "BT-106"),
            .. Optional(d, "Summe der Rabatte", "BT-107"),
            .. Optional(d, "Summe der Zuschläge", "BT-108"),
            .. Always(d, "Netto", "BT-109"),
            .. Always(d, "Umsatzsteuer", "BT-110"),
            .. Optional(d, "Umsatzsteuer in Buchungswährung", "BT-111"),
            .. Always(d, "Brutto", "BT-112"),
            .. Optional(d, "Bereits gezahlt", "BT-113"),
            .. Optional(d, "Rundung", "BT-114"),
            .. Always(d, "Zu zahlen", "BT-115"),
            .. Always(d, "Währung", "BT-5", ViewedText.Currency),
            .. Optional(d, "Buchungswährung der Umsatzsteuer", "BT-6", ViewedText.Currency),
        ]);

        yield return new("Zahlung",
        [
            .. Always(d, "Fällig am", "BT-9", ViewedText.Date),
            .. Always(d, "Zahlungsbedingungen", "BT-20"),
            .. Optional(d, "Verwendungszweck", "BT-83"),
            .. _invoice.Payments.SelectMany(item => (IEnumerable<PageEntry>)
            [
                .. Optional(item, "Zahlungsweg", "BT-81", ViewedText.PaymentMeans),
                .. Optional(item, "Erläuterung", "BT-82"),
                .. Optional(item, "Kontoinhaber", "BT-85"),
                .. Optional(item, "IBAN oder Kontonummer", "BT-84"),
                .. Optional(item, "BIC", "BT-86"),
                .. Optional(item, "Karte", "BT-87"),
                .. Optional(item, "Karteninhaber", "BT-88"),
                .. Optional(item, "Abbuchung vom Konto", "BT-91"),
            ]),
            .. Optional(d, "Mandatsreferenz", "BT-89"),
            .. Optional(d, "Gläubiger-ID", "BT-90"),
        ]);

        yield return new("Bemerkungen", [.. _invoice.Notes.SelectMany(Note)]);

        yield return new("Anlagen", [.. _invoice.Attachments.Select(Attachment)]);

        yield return new("Format",
        [
            .. Always(d, "Profil", "BT-24", CiiConstants.DescribeProfile),
            .. Optional(d, "Geschäftsprozess", "BT-23"),
        ]);
    }

    // ------------------------------------------------------------- Bausteine

    private static string Text(string text) => text;

    private IEnumerable<PageEntry> Always(
        ViewedGroup group, string label, string term, Func<string, string>? format = null)
        => [.. Optional(group, label, term, format).DefaultIfEmpty(new PageEntry(label, Missing))];

    /// <summary>
    /// Steht eine Angabe mehrfach in der Datei, stehen alle Werte untereinander,
    /// derselbe Wert aber nur einmal.
    /// </summary>
    private IEnumerable<PageEntry> Optional(
        ViewedGroup group, string label, string term, Func<string, string>? format = null)
    {
        string text = string.Join('\n', Take(group, term, format).Distinct(StringComparer.Ordinal));

        return text.Length == 0 ? [] : [new PageEntry(label, text)];
    }

    private IEnumerable<PageEntry> Joined(
        ViewedGroup group, string label, string separator, params (string Term, Func<string, string> Format)[] parts)
    {
        string text = string.Join(separator, parts.SelectMany(part => Take(group, part.Term, part.Format)));

        return text.Length == 0 ? [] : [new PageEntry(label, text)];
    }

    private List<string> Take(ViewedGroup group, string term, Func<string, string>? format = null)
    {
        List<string> texts = [];

        foreach (ViewedValue value in group.Values.Where(value => value.Term == term))
        {
            _shown.Add(value);
            texts.Add(IsAmount(term)
                ? ViewedText.Amount(value.Text, value.Qualifier ?? _currency)
                : WithList((format ?? Text)(value.Text), value));
        }

        return texts;
    }

    /// <summary>Die Liste einer Kennung sagt, wer sie vergibt. „VA“, „FC“ und „SEPA“ sagt schon die Beschriftung.</summary>
    private static string WithList(string text, ViewedValue value) => value.Qualifier switch
    {
        null or "VA" or "FC" or "SEPA" => text,
        "EM" => $"{text} (E-Mail)",
        _ => $"{text} (Liste {value.Qualifier})",
    };

    private static bool IsAmount(string term) => term
        is "BT-92" or "BT-93" or "BT-106" or "BT-107" or "BT-108" or "BT-109" or "BT-110" or "BT-111" or "BT-112"
        or "BT-113" or "BT-114" or "BT-115" or "BT-116" or "BT-117" or "BT-131" or "BT-146" or "BT-147" or "BT-148";

    private IEnumerable<PageEntry> Address(
        ViewedGroup group, bool always, string street, string addition, string secondAddition,
        string postalCode, string city, string region, string country)
    {
        string place = string.Join(' ', [.. Take(group, postalCode), .. Take(group, city)]);
        string text = string.Join(
            '\n',
            ((IEnumerable<string>)
            [
                .. Take(group, street), .. Take(group, addition), .. Take(group, secondAddition), place,
                .. Take(group, region), .. Take(group, country, ViewedText.Country),
            ]).Where(line => line.Length > 0));

        return text.Length > 0 ? [new PageEntry("Anschrift", text)]
            : always ? [new PageEntry("Anschrift", Missing)]
            : [];
    }

    private PageEntry Charge(ViewedGroup item)
    {
        string label = string.Join(' ', Take(item, "CHARGE")) switch
        {
            "true" or "1" => "Zuschlag",
            "false" or "0" => "Rabatt",
            _ => "Rabatt oder Zuschlag",
        };

        List<string> parts = [string.Join(", ", Take(item, "BT-92").DefaultIfEmpty(Missing))];

        Add(parts, "", Take(item, "BT-97"));
        Add(parts, "Grund Nr. ", Take(item, "BT-98"));

        List<string> basis = Take(item, "BT-93");
        List<string> percent = Take(item, "BT-94", ViewedText.Percent);

        if (percent.Count > 0 || basis.Count > 0)
        {
            parts.Add(string.Join(" von ", [.. percent, .. basis]));
        }

        Add(parts, "Steuer ", [.. Take(item, "BT-95", ViewedText.VatCategory), .. Take(item, "BT-96", ViewedText.Percent)]);

        return new PageEntry(label, string.Join('\n', parts));
    }

    private IEnumerable<PageEntry> Tax(ViewedGroup item)
    {
        string label = string.Join(
            ", ", [.. Take(item, "BT-118", ViewedText.VatCategory), .. Take(item, "BT-119", ViewedText.Percent)]);
        List<string> parts = [];

        Add(parts, "Netto ", [.. Take(item, "BT-116").DefaultIfEmpty(Missing)]);
        Add(parts, "Steuer ", [.. Take(item, "BT-117").DefaultIfEmpty(Missing)]);
        Add(parts, "Begründung: ", Take(item, "BT-120"));
        Add(parts, "Begründung: ", Take(item, "BT-121", ViewedText.ExemptionCode));

        yield return new PageEntry(label.Length == 0 ? Missing : label, string.Join('\n', parts));
    }

    private IEnumerable<PageEntry> Note(ViewedGroup item)
    {
        string label = string.Join(", ", Take(item, "BT-21"));

        yield return new PageEntry(
            label.Length == 0 ? "Bemerkung" : $"Bemerkung ({label})",
            string.Join('\n', Take(item, "BT-22").DefaultIfEmpty(Missing)));
    }

    private PageEntry Attachment(ViewedGroup item)
    {
        List<string> parts = [];

        Add(parts, "", Take(item, "BT-125-2"));
        Add(parts, "", Take(item, "BT-123"));
        Add(parts, "Größe ", Take(item, "BT-125", ViewedText.AttachmentSize));
        Add(parts, "Dateityp ", Take(item, "BT-125-1"));
        Add(parts, "Adresse ", Take(item, "BT-124"));

        return new PageEntry(
            string.Join(", ", Take(item, "BT-122")) is { Length: > 0 } number ? number : "Anlage",
            parts.Count == 0 ? Missing : string.Join('\n', parts));
    }

    private PageLine BuildLine(ViewedLine line)
    {
        ViewedGroup l = line.Details;
        List<string> texts = [.. Take(l, "BT-153").DefaultIfEmpty(Missing), .. Take(l, "BT-154")];

        Add(texts, "Bemerkung: ", Take(l, "BT-127"));
        Add(texts, "Artikelnummer: ", Take(l, "BT-155"));
        Add(texts, "Artikelnummer des Käufers: ", Take(l, "BT-156"));
        Add(texts, "Artikelkennung: ", Take(l, "BT-157"));
        Add(texts, "Einordnung: ", Take(l, "BT-158"));
        Add(texts, "Fassung der Einordnung: ", Take(l, "BT-158-2"));
        Add(texts, "Ursprungsland: ", Take(l, "BT-159", ViewedText.Country));

        List<string> names = Take(l, "BT-160");
        List<string> values = Take(l, "BT-161");

        for (int index = 0; index < Math.Max(names.Count, values.Count); index++)
        {
            texts.Add($"{names.ElementAtOrDefault(index) ?? Missing}: {values.ElementAtOrDefault(index) ?? Missing}");
        }

        Add(texts, "Leistung von ", Take(l, "BT-134", ViewedText.Date));
        Add(texts, "Leistung bis ", Take(l, "BT-135", ViewedText.Date));
        Add(texts, "Bestellposition: ", Take(l, "BT-132"));
        Add(texts, "Gegenstand: ", Take(l, "BT-128"));
        Add(texts, "Buchungsreferenz: ", Take(l, "BT-133"));

        foreach (PageEntry charge in line.Charges.Select(Charge))
        {
            texts.Add($"{charge.Label}: {charge.Text.Replace("\n", ", ", StringComparison.Ordinal)}");
        }

        List<string> prices = [.. Take(l, "BT-146").DefaultIfEmpty(Missing)];

        Add(prices, "je ", Basis(l, "BT-149", "BT-150"));
        Add(prices, "vor Nachlass ", Take(l, "BT-148"));
        Add(prices, "Nachlass ", Take(l, "BT-147"));
        Add(prices, "vor Nachlass je ", Basis(l, "BT-149-G", "BT-150-G"));

        return new PageLine(
            string.Join('\n', Take(l, "BT-126").DefaultIfEmpty(Missing)),
            string.Join('\n', texts),
            string.Join(' ', [.. Take(l, "BT-129", ViewedText.Quantity).DefaultIfEmpty(Missing), .. Take(l, "BT-130", ViewedText.Unit)]),
            string.Join('\n', prices),
            string.Join('\n', [.. Take(l, "BT-151", ViewedText.VatCategory).DefaultIfEmpty(Missing), .. Take(l, "BT-152", ViewedText.Percent)]),
            string.Join('\n', Take(l, "BT-131").DefaultIfEmpty(Missing)));
    }

    /// <summary>Die Menge, für die der Preis gilt. „Je 1“ ist der Normalfall und sagt nichts Neues.</summary>
    private List<string> Basis(ViewedGroup line, string quantity, string unit)
    {
        List<string> quantities = Take(line, quantity, ViewedText.Quantity);
        List<string> units = Take(line, unit, ViewedText.Unit);

        return quantities is ["1"] ? [] : quantities.Count == 0 ? units : [string.Join(' ', [.. quantities, .. units])];
    }

    private static void Add(List<string> texts, string label, List<string> values)
    {
        if (values.Count > 0)
        {
            texts.Add(label + string.Join(", ", values));
        }
    }

    private PageEntry[] BuildNotShown()
    {
        IEnumerable<ViewedGroup> groups =
        [
            _invoice.Document, .. _invoice.Notes, .. _invoice.PrecedingInvoices, .. _invoice.Payments,
            .. _invoice.Charges, .. _invoice.Taxes, .. _invoice.Attachments,
            .. _invoice.Lines.SelectMany(line => line.Charges.Prepend(line.Details)),
        ];

        PageEntry[] all =
        [
            .. groups.SelectMany(group => group.Values).Where(value => !_shown.Contains(value))
                .Select(value => new PageEntry(value.Term, value.Text)),
            .. _invoice.Unread.Select(value => new PageEntry(
                value.Path, value.Count == 1 ? value.Text : $"{value.Text} (insgesamt {value.Count}-mal)")),
        ];

        return all.Length <= MaximumNotShown
            ? all
            : [.. all.Take(MaximumNotShown), new PageEntry("Weitere", $"{all.Length - MaximumNotShown} Stellen")];
    }
}
