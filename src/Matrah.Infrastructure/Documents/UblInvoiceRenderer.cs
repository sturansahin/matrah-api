using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Resolvers;
using System.Xml.Schema;
using System.Xml.Xsl;
using Matrah.Application.Documents;
using Microsoft.Extensions.Configuration;

namespace Matrah.Infrastructure.Documents;

internal sealed class UblInvoiceRenderer : IInvoiceDocumentRenderer
{
    private const string TemplateResource = "Matrah.Infrastructure.Documents.InvoicePreview.xslt";
    private readonly Lazy<XmlSchemaSet?> schemas;
    private readonly XslCompiledTransform transform = new();

    public UblInvoiceRenderer(IConfiguration configuration)
    {
        schemas = new Lazy<XmlSchemaSet?>(() => LoadSchemas(configuration["UblTr:SchemaDirectory"]));
        using var resource = typeof(UblInvoiceRenderer).Assembly.GetManifestResourceStream(TemplateResource)
            ?? throw new InvalidOperationException("Fatura önizleme şablonu bulunamadı.");
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        StylesheetBase64 = Convert.ToBase64String(buffer.ToArray());
        buffer.Position = 0;
        using var input = XmlReader.Create(buffer, ReaderSettings());
        transform.Load(input, XsltSettings.Default, stylesheetResolver: null);
    }

    public string StylesheetBase64 { get; }

    public InvoiceSchemaReport Validate(string xml)
    {
        var schema = schemas.Value;
        if (schema is null)
            return new("unavailable", "GİB UBL-TR 1.2.1 şemaları yüklenmedi. UblTr__SchemaDirectory ayarını kontrol edin.", []);

        var issues = new List<InvoiceSchemaIssue>();
        var settings = ReaderSettings();
        settings.ValidationType = ValidationType.Schema;
        settings.Schemas = schema;
        settings.ValidationEventHandler += (_, error) =>
            issues.Add(new(error.Exception.LineNumber, error.Exception.LinePosition, error.Message));

        try
        {
            using var text = new StringReader(xml);
            using var reader = XmlReader.Create(text, settings);
            while (reader.Read()) { }
        }
        catch (XmlException error)
        {
            issues.Add(new(error.LineNumber, error.LinePosition, error.Message));
        }
        return issues.Count == 0
            ? new("valid", "GİB UBL-TR 1.2.1 fatura XSD kontrolü geçti.", [])
            : new("invalid", "GİB UBL-TR 1.2.1 fatura XSD kontrolü hata buldu.", issues);
    }

    public string Render(string xml)
    {
        using var input = new StringReader(xml);
        using var reader = XmlReader.Create(input, ReaderSettings());
        using var output = new MemoryStream();
        using (var writer = XmlWriter.Create(output, transform.OutputSettings!))
            transform.Transform(reader, arguments: null, writer, documentResolver: null);
        return Encoding.UTF8.GetString(output.ToArray()).TrimStart('\uFEFF');
    }

    private static XmlSchemaSet? LoadSchemas(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            return null;

        try
        {
            var root = Path.GetFullPath(directory);
            var main = Path.Combine(root, "maindoc", "UBL-Invoice-2.1.xsd");
            var common = Path.Combine(root, "common");
            if (!File.Exists(main) || !Directory.Exists(common))
                return null;

            // Schema imports resolve only to the files loaded from the operator's local GİB package.
            var resolver = new XmlPreloadedResolver(XmlKnownDtds.None);
            foreach (var file in Directory.EnumerateFiles(common, "*.xsd"))
                resolver.Add(new Uri(file), ReadSchema(file));

            var result = new XmlSchemaSet { XmlResolver = resolver };
            result.ValidationEventHandler += (_, error) => throw error.Exception;
            using var fileStream = File.OpenRead(main);
            using var input = XmlReader.Create(fileStream, ReaderSettings(), new Uri(main).AbsoluteUri);
            result.Add(UblInvoiceBuilder.InvoiceNamespace.NamespaceName, input);
            result.Compile();
            result.XmlResolver = null;
            return result;
        }
        catch (Exception error) when (error is XmlException or XmlSchemaException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static byte[] ReadSchema(string file)
    {
        if (Path.GetFileName(file) != "UBL-xmldsig-core-schema-2.1.xsd")
            return File.ReadAllBytes(file);

        // This schema in the GİB package carries an internal DTD. Read it offline and preload plain XSD.
        var settings = ReaderSettings();
        settings.DtdProcessing = DtdProcessing.Parse;
        settings.MaxCharactersFromEntities = 8192;
        using var stream = File.OpenRead(file);
        using var reader = XmlReader.Create(stream, settings);
        var schema = XDocument.Load(reader);
        schema.DocumentType?.Remove();
        using var output = new MemoryStream();
        schema.Save(output);
        return output.ToArray();
    }

    private static XmlReaderSettings ReaderSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = 10_000_000
    };
}
