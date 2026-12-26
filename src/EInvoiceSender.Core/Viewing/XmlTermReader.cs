using System.Collections;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace EInvoiceSender.Core.Viewing;

/// <summary>Wo eine Angabe der Norm in einer XML-Sprache steht.</summary>
/// <param name="Term">Nummer der Norm.</param>
/// <param name="Path">XPath ab dem Element der Gruppe.</param>
/// <param name="QualifierPath">
/// XPath ab dem Wert zu dem, was ihn näher bestimmt. Ohne Angabe gelten dafür
/// die üblichen Attribute, etwa die Währung eines Betrags.
/// </param>
internal sealed record TermPath(string Term, string Path, string? QualifierPath = null);

/// <summary>
/// Liest Angaben nach einer Zuordnungstabelle und merkt sich dabei jede Stelle.
/// Was am Ende übrig ist, hat niemand gelesen, und das Fenster nennt es. So kann
/// keine Angabe verschwinden, nur weil sie in der Tabelle fehlt.
/// </summary>
internal sealed class XmlTermReader(XElement root, IXmlNamespaceResolver namespaces)
{
    private const int MaximumTextLength = 200;

    /// <summary>Attribute, die einen Wert näher bestimmen und mit ihm angezeigt werden.</summary>
    private static readonly string[] Qualifiers = ["schemeID", "listID", "currencyID"];

    private readonly HashSet<XObject> _read = [];

    public IEnumerable<XElement> Elements(XElement context, string path)
        => context.XPathSelectElements(path, namespaces);

    public ViewedGroup Group(XElement context, IEnumerable<TermPath> paths)
        => new([.. paths.SelectMany(path => Values(context, path))]);

    public IReadOnlyList<ViewedGroup> Groups(XElement context, string path, IReadOnlyList<TermPath> paths)
        => [.. Elements(context, path).Select(element => Group(element, paths)).Where(group => group.Values.Count > 0)];

    /// <summary>
    /// Übergeht feste Werte, die nur der XML-Sprache dienen, etwa „VAT“. Steht
    /// etwas anderes da, bleibt die Stelle ungelesen und wird genannt.
    /// </summary>
    public void Ignore(string path, params string[] expected)
    {
        foreach (XObject item in Select(root, path))
        {
            if (expected.Contains(TextOf(item), StringComparer.OrdinalIgnoreCase))
            {
                _read.Add(item);
            }
        }
    }

    /// <summary>Alle Werte, die nicht gelesen wurden; gleiche Stellen sind zusammengefasst.</summary>
    public IReadOnlyList<UnreadValue> Unread()
    {
        IEnumerable<XObject> leaves = root.DescendantsAndSelf().SelectMany(element =>
            element.Attributes()
                .Where(attribute => !attribute.IsNamespaceDeclaration
                                    && attribute.Name.NamespaceName != "http://www.w3.org/2001/XMLSchema-instance")
                .Cast<XObject>()
                .Concat(element.HasElements ? [] : [element]));

        return
        [
            .. leaves
                .Where(item => !_read.Contains(item) && TextOf(item).Length > 0)
                .GroupBy(PathOf, StringComparer.Ordinal)
                .Select(group => new UnreadValue(group.Key, Shorten(TextOf(group.First())), group.Count())),
        ];
    }

    private IEnumerable<ViewedValue> Values(XElement context, TermPath path)
    {
        foreach (XObject item in Select(context, path.Path))
        {
            string text = TextOf(item);

            // Ein Element mit Unterelementen hat keinen eigenen Wert. Seine
            // Teile bleiben ungelesen und fallen dadurch auf.
            if (text.Length == 0 || item is XElement { HasElements: true } || !_read.Add(item))
            {
                continue;
            }

            string? qualifier = null;

            if (item is XElement element)
            {
                XObject? found = path.QualifierPath is { } qualifierPath
                    ? Select(element, qualifierPath).FirstOrDefault()
                    : Qualifiers.Select(name => element.Attribute(name))
                        .FirstOrDefault(attribute => attribute is not null);

                if (found is not null)
                {
                    _read.Add(found);
                    qualifier = TextOf(found);
                }

                text = ReadDate(element, text) ?? text;
            }

            yield return new ViewedValue(path.Term, text, string.IsNullOrEmpty(qualifier) ? null : qualifier);
        }
    }

    /// <summary>
    /// Ein Datum in CII trägt sein Format als Zahl; 102 ist <c>JJJJMMTT</c>.
    /// Jedes andere bleibt, wie es dasteht, und das Format fällt als ungelesen auf.
    /// </summary>
    private string? ReadDate(XElement element, string text)
    {
        if (element.Attribute("format") is not { Value: "102" } format
            || !DateOnly.TryParseExact(
                text, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            return null;
        }

        _read.Add(format);

        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private IEnumerable<XObject> Select(XElement context, string path)
        => ((IEnumerable)context.XPathEvaluate(path, namespaces)).OfType<XObject>();

    private static string TextOf(XObject item) => (item switch
    {
        XElement element => element.Value,
        XAttribute attribute => attribute.Value,
        _ => string.Empty,
    }).Trim();

    private static string PathOf(XObject item)
    {
        XElement? element = item as XElement ?? item.Parent;
        string path = string.Join('/', element!.AncestorsAndSelf().Reverse().Skip(1).Select(e => e.Name.LocalName));

        return item is XAttribute attribute ? $"{path}/@{attribute.Name.LocalName}" : path;
    }

    private static string Shorten(string text)
        => text.Length <= MaximumTextLength ? text : text[..MaximumTextLength] + " …";
}
