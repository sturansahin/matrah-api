using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;

namespace Matrah.Infrastructure.Documents;

internal static partial class RestrictedInvoiceStylesheet
{
    private static readonly XNamespace Xsl = "http://www.w3.org/1999/XSL/Transform";
    private static readonly HashSet<string> Html = new(StringComparer.OrdinalIgnoreCase)
    {
        "html", "head", "title", "body", "div", "section", "header", "footer", "h1", "h2", "h3", "p", "span",
        "strong", "b", "small", "br", "table", "thead", "tbody", "tfoot", "tr", "th", "td", "ul", "li", "ol"
    };

    internal static XslCompiledTransform? TryCompile(string stylesheet)
    {
        if (stylesheet.Length > 32_000)
            return null;

        try
        {
            using var text = new StringReader(stylesheet);
            using var reader = XmlReader.Create(text, UblInvoiceRenderer.ReaderSettings());
            var document = XDocument.Load(reader);
            var root = document.Root;
            if (root?.Name != Xsl + "stylesheet" || (string?)root.Attribute("version") != "1.0" ||
                !OnlyAttributes(root, "version") || root.Descendants().Take(401).Count() > 400)
                return null;

            var templates = root.Elements(Xsl + "template").ToArray();
            if (templates.Length != 1 || root.Elements(Xsl + "output").Skip(1).Any() ||
                root.Elements().Any(element => element.Name != Xsl + "template" && (element.Name != Xsl + "output" ||
                    !OnlyAttributes(element, "method") || (string?)element.Attribute("method") != "html")))
                return null;

            var template = templates[0];
            var pattern = (string?)template.Attribute("match");
            if (!OnlyAttributes(template, "match") || pattern is null ||
                (pattern != "/" && (!PathPattern().IsMatch(pattern) || !pattern.EndsWith(":Invoice", StringComparison.Ordinal))) ||
                template.Descendants().Any(element => !Allowed(element)))
                return null;

            using var source = document.CreateReader();
            var transform = new XslCompiledTransform();
            transform.Load(source, XsltSettings.Default, stylesheetResolver: null);
            return transform;
        }
        catch (Exception error) when (error is XmlException or XsltException or InvalidOperationException)
        {
            return null;
        }
    }

    private static bool Allowed(XElement element)
    {
        if (element.Name.Namespace == XNamespace.None)
            return Html.Contains(element.Name.LocalName) && OnlyAttributes(element, "class", "colspan", "rowspan");
        if (element.Name.Namespace != Xsl)
            return false;

        return element.Name.LocalName switch
        {
            "value-of" => OnlyAttributes(element, "select") && IsPath(element, "select"),
            "if" => OnlyAttributes(element, "test") && IsPath(element, "test"),
            "for-each" => OnlyAttributes(element, "select") && IsPath(element, "select") &&
                ((string?)element.Attribute("select"))!.EndsWith(":InvoiceLine", StringComparison.Ordinal) &&
                !element.Ancestors(Xsl + "for-each").Any(),
            "text" => OnlyAttributes(element) && !element.HasElements,
            _ => false
        };
    }

    private static bool OnlyAttributes(XElement element, params string[] allowed) => element.Attributes().All(attribute =>
        attribute.IsNamespaceDeclaration ||
        (attribute.Name.Namespace == XNamespace.None && allowed.Contains(attribute.Name.LocalName) &&
         !attribute.Value.Contains('{') && !attribute.Value.Contains('}')));

    private static bool IsPath(XElement element, string attribute) =>
        (string?)element.Attribute(attribute) is { } value && PathPattern().IsMatch(value);

    [GeneratedRegex(@"\A/?[A-Za-z][A-Za-z0-9]*:[A-Za-z][A-Za-z0-9]*(/[A-Za-z][A-Za-z0-9]*:[A-Za-z][A-Za-z0-9]*){0,10}\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex PathPattern();
}
