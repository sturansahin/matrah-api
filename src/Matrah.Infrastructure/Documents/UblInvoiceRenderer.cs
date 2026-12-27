using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Resolvers;
using System.Xml.Schema;
using System.Xml.Xsl;
using Matrah.Application.Documents;
using Matrah.Domain.Common;
using Microsoft.Extensions.Configuration;
using QRCoder;

namespace Matrah.Infrastructure.Documents;

internal sealed class UblInvoiceRenderer : IInvoiceDocumentRenderer
{
    private const string TemplateResource = "Matrah.Infrastructure.Documents.InvoicePreview.xslt";
    private static readonly XNamespace Cbc = UblInvoiceBuilder.Basic;
    private static readonly XNamespace Cac = UblInvoiceBuilder.Aggregate;
    private readonly Lazy<XmlSchemaSet?> schemas;
    private readonly Lazy<XmlSchemaSet?> responseSchemas;
    private readonly XslCompiledTransform transform = new();

    public UblInvoiceRenderer(IConfiguration configuration)
    {
        var directory = configuration["UblTr:SchemaDirectory"];
        schemas = new Lazy<XmlSchemaSet?>(() => LoadSchemas(directory, "UBL-Invoice-2.1.xsd", UblInvoiceBuilder.InvoiceNamespace.NamespaceName));
        responseSchemas = new Lazy<XmlSchemaSet?>(() => LoadSchemas(directory, "UBL-ApplicationResponse-2.1.xsd",
            "urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2"));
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
    public bool SupportsStylesheet(string stylesheet) => RestrictedInvoiceStylesheet.TryCompile(stylesheet) is not null;

    public InvoiceSchemaReport Validate(string xml) => ValidateDocument(xml, schemas.Value, UblInvoiceBuilder.InvoiceNamespace + "Invoice");
    public InvoiceSchemaReport ValidateResponse(string xml) => ValidateDocument(xml, responseSchemas.Value,
        XName.Get("ApplicationResponse", "urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2"));

    private static InvoiceSchemaReport ValidateDocument(string xml, XmlSchemaSet? schema, XName expected)
    {
        var isInvoice = expected.LocalName == "Invoice";
        if (schema is null)
            return new("unavailable", "GİB UBL-TR 1.2.1 şemaları yüklenmedi. UblTr__SchemaDirectory ayarını kontrol edin.", []);

        var issues = new List<InvoiceSchemaIssue>();
        var settings = ReaderSettings();
        settings.ValidationType = ValidationType.Schema;
        settings.Schemas = schema;
        settings.ValidationEventHandler += (_, error) =>
        {
            if (issues.Count < 50)
                issues.Add(new(error.Exception.LineNumber, error.Exception.LinePosition, error.Message));
        };

        try
        {
            using var text = new StringReader(xml);
            using var reader = XmlReader.Create(text, settings);
            while (reader.Read()) { }
            if (issues.Count == 0)
            {
                var root = ReadDocument(xml).Root;
                if (root?.Name != expected)
                    issues.Add(new(0, 0, "Beklenen UBL belge kökü bulunamadı."));
                else if (isInvoice)
                    new UblXmlInspection(root).AddBusinessIssues(issues);
            }
        }
        catch (XmlException error)
        {
            issues.Add(new(error.LineNumber, error.LinePosition, error.Message));
        }
        return issues.Count == 0
            ? new("valid", isInvoice ? "GİB UBL-TR 1.2.1 fatura XSD kontrolü geçti." : "GİB UBL-TR uygulama yanıtı XSD kontrolü geçti.", [])
            : new("invalid", "UBL-TR şema veya demo belge tutarlılığı kontrolü hata buldu.", issues);
    }

    public string Render(string xml, InvoicePreviewStyle? style = null)
    {
        var document = ReadDocument(xml);
        var selected = style?.Stylesheet is { } custom ? RestrictedInvoiceStylesheet.TryCompile(custom) : null;
        return Transform(document, selected ?? transform, style);
    }

    public Result<LocalInvoicePreview> PreviewLocal(string xml, InvoicePreviewStyle? style)
    {
        XDocument document;
        try
        {
            document = ReadDocument(xml);
        }
        catch (XmlException)
        {
            return Result<LocalInvoicePreview>.Failure(DomainError.Validation("Document.InvalidXml", "Güvenli ve geçerli bir XML fatura seçin."));
        }

        var root = document.Root;
        if (root?.Name != UblInvoiceBuilder.InvoiceNamespace + "Invoice" || root.Elements(Cac + "InvoiceLine").Skip(100).Any())
            return Result<LocalInvoicePreview>.Failure(DomainError.Validation("Document.InvalidInvoice", "En fazla 100 satırlı bir UBL fatura seçin."));

        var embedded = root.Elements(Cac + "AdditionalDocumentReference")
            .FirstOrDefault(reference => (string?)reference.Element(Cbc + "DocumentType") == "XSLT" ||
                (string?)reference.Element(Cbc + "DocumentTypeCode") == "XSLT")?
            .Element(Cac + "Attachment")?.Element(Cbc + "EmbeddedDocumentBinaryObject")?.Value;

        XslCompiledTransform? selected = null;
        var source = "default";
        if (style?.Stylesheet is { } custom)
        {
            selected = RestrictedInvoiceStylesheet.TryCompile(custom);
            source = selected is null ? "default-unsupported" : "selected";
        }
        else if (embedded is not null)
        {
            selected = embedded == StylesheetBase64 ? transform : ReadEmbedded(embedded);
            source = selected is null ? "default-unsupported" : "embedded";
        }
        if (style is not null && source == "default")
            source = "selected";

        try
        {
            return Result<LocalInvoicePreview>.Success(new(Transform(document, selected ?? transform, style), source, Validate(xml)));
        }
        catch (Exception error) when (selected is not null && selected != transform && error is XmlException or XsltException)
        {
            return Result<LocalInvoicePreview>.Success(new(Transform(document, transform, style), "default-unsupported", Validate(xml)));
        }
    }

    private static XslCompiledTransform? ReadEmbedded(string base64)
    {
        if (base64.Length > 48_000)
            return null;
        var buffer = new byte[32_000];
        return Convert.TryFromBase64String(base64, buffer, out var bytes)
            ? RestrictedInvoiceStylesheet.TryCompile(Encoding.UTF8.GetString(buffer, 0, bytes))
            : null;
    }

    private static string Transform(XDocument document, XslCompiledTransform stylesheet, InvoicePreviewStyle? style)
    {
        var arguments = new XsltArgumentList();
        if (document.Root is { } root && new UblXmlInspection(root).QrJson() is { } payload && payload.Length <= 2000)
        {
            using var data = QRCodeGenerator.GenerateQrCode(payload, QRCodeGenerator.ECCLevel.M);
            using var qr = new SvgQRCode(data);
            arguments.AddParam("qrImage", "", "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(qr.GetGraphic(4))));
        }
        arguments.AddParam("brandHeading", "", style?.Heading ?? "");
        arguments.AddParam("iban", "", style?.Iban ?? "");
        arguments.AddParam("logoImage", "", style?.LogoBase64 is { } logo ? "data:image/png;base64," + logo : "");
        using var reader = document.CreateReader();
        using var output = new PreviewStream();
        using (var writer = XmlWriter.Create(output, stylesheet.OutputSettings!))
            stylesheet.Transform(reader, arguments, writer, documentResolver: null);
        return Encoding.UTF8.GetString(output.ToArray()).TrimStart('\uFEFF');
    }

    private static XDocument ReadDocument(string xml)
    {
        using var text = new StringReader(xml);
        using var reader = XmlReader.Create(text, ReaderSettings());
        return XDocument.Load(reader);
    }

    private static XmlSchemaSet? LoadSchemas(string? directory, string filename, string targetNamespace)
    {
        if (string.IsNullOrWhiteSpace(directory))
            return null;

        try
        {
            var root = Path.GetFullPath(directory);
            var main = Path.Combine(root, "maindoc", filename);
            var common = Path.Combine(root, "common");
            if (!File.Exists(main) || !Directory.Exists(common))
                return null;

            var resolver = new XmlPreloadedResolver(XmlKnownDtds.None);
            foreach (var file in Directory.EnumerateFiles(common, "*.xsd"))
                resolver.Add(new Uri(file), ReadSchema(file));

            var result = new XmlSchemaSet { XmlResolver = resolver };
            result.ValidationEventHandler += (_, error) => throw error.Exception;
            using var fileStream = File.OpenRead(main);
            using var input = XmlReader.Create(fileStream, ReaderSettings(), new Uri(main).AbsoluteUri);
            result.Add(targetNamespace, input);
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

        // The official local schema uses internal declarations; invoice and stylesheet readers prohibit DTDs.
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

    internal static XmlReaderSettings ReaderSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = 2_000_000
    };

    private sealed class PreviewStream : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count)
        {
            Check(count);
            base.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            Check(buffer.Length);
            base.Write(buffer);
        }

        public override void WriteByte(byte value)
        {
            Check(1);
            base.WriteByte(value);
        }

        private void Check(int count)
        {
            if (Position + count > 4_000_000)
                throw new XmlException("Fatura önizleme boyutu sınırı aşıldı.");
        }
    }
}
