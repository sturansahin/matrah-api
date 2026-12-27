using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Matrah.Domain.Accounting;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;

namespace Matrah.Application.Documents;

public static class UblInvoiceBuilder
{
    public static readonly XNamespace InvoiceNamespace = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    public static readonly XNamespace Basic = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    public static readonly XNamespace Aggregate = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Extension = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
    private static readonly XNamespace Demo = "urn:matrah:demo:invoice:1";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private const string Currency = "TRY";

    public static string Build(Invoice invoice, InvoiceParties parties, string stylesheetBase64)
    {
        var lines = invoice.Lines.OrderBy(line => line.LineNumber).ToArray();
        var withheldByLine = InvoiceVariants.AllocateWithholding(lines, invoice.WithholdingPercent);
        var doc = new XDocument(
            new XElement(InvoiceNamespace + "Invoice",
                new XAttribute(XNamespace.Xmlns + "cbc", Basic),
                new XAttribute(XNamespace.Xmlns + "cac", Aggregate),
                new XAttribute(XNamespace.Xmlns + "ext", Extension),
                new XElement(Extension + "UBLExtensions",
                    new XElement(Extension + "UBLExtension",
                        new XElement(Extension + "ExtensionContent", new XElement(Demo + "UnsignedDemo")))),
                Cbc("UBLVersionID", "2.1"),
                Cbc("CustomizationID", "TR1.2.1"),
                Cbc("ProfileID", InvoiceVariants.ProfileCode(invoice.Profile)),
                Cbc("ID", invoice.InvoiceNumber!),
                Cbc("CopyIndicator", "false"),
                Cbc("UUID", invoice.Ettn!.Value.ToString("D")),
                Cbc("IssueDate", Date(invoice.IssueDate)),
                Cbc("InvoiceTypeCode", InvoiceVariants.TypeCode(invoice.Kind)),
                Cbc("Note", "MatrahDesk imzasız demo belgesi."),
                Optional("Note", invoice.Notes),
                Cbc("Note", TurkishAmount.Spell(invoice.PayableAmount)),
                Cbc("DocumentCurrencyCode", Currency),
                Cbc("LineCountNumeric", invoice.Lines.Count),
                invoice.OriginalInvoiceNumber is { } originalNumber && invoice.OriginalInvoiceIssueDate is { } originalDate
                    ? Cac("BillingReference", Cac("InvoiceDocumentReference",
                        Cbc("ID", originalNumber), Cbc("IssueDate", Date(originalDate)), Cbc("DocumentType", "IADE")))
                    : null,
                invoice.Profile == InvoiceProfile.EArchive
                    ? Cac("AdditionalDocumentReference", Cbc("ID", "ELEKTRONIK"),
                        Cbc("IssueDate", Date(invoice.IssueDate)), Cbc("DocumentTypeCode", "SendingType"))
                    : null,
                StylesheetAttachment(invoice, stylesheetBase64),
                // The Turkish XSD requires this wrapper; the demo leaves its digital attachment empty.
                Cac("Signature", TaxId(parties.Supplier),
                    Cac("SignatoryParty", Identification(parties.Supplier), Address(parties.Supplier)),
                    Cac("DigitalSignatureAttachment")),
                Cac("AccountingSupplierParty", Party(parties.Supplier)),
                Cac("AccountingCustomerParty", Party(parties.Customer)),
                invoice.DueDate is { } due ? Cac("PaymentTerms", Cbc("PaymentDueDate", Date(due))) : null,
                TaxTotal(lines, invoice),
                WithholdingTotal(invoice, invoice.TotalVatAmount, invoice.WithheldVatAmount),
                Cac("LegalMonetaryTotal",
                    Amount("LineExtensionAmount", invoice.TaxExclusiveAmount),
                    Amount("TaxExclusiveAmount", invoice.TaxExclusiveAmount),
                    Amount("TaxInclusiveAmount", invoice.TaxExclusiveAmount + invoice.TotalVatAmount),
                    invoice.AllowanceTotalAmount > 0m ? Amount("AllowanceTotalAmount", invoice.AllowanceTotalAmount) : null,
                    Amount("PayableAmount", invoice.PayableAmount)),
                lines.Select((line, index) => Line(line, invoice, withheldByLine[index]))));

        return WriteXml(doc);
    }

    internal static string WriteXml(XDocument doc)
    {
        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true }))
            doc.Save(writer);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static XElement StylesheetAttachment(Invoice invoice, string stylesheetBase64) =>
        Cac("AdditionalDocumentReference",
            Cbc("ID", invoice.InvoiceNumber + "-XSLT"),
            Cbc("IssueDate", Date(invoice.IssueDate)),
            Cbc("DocumentType", "XSLT"),
            Cac("Attachment", new XElement(Basic + "EmbeddedDocumentBinaryObject",
                new XAttribute("mimeCode", "application/xml"),
                new XAttribute("encodingCode", "Base64"),
                new XAttribute("characterSetCode", "UTF-8"),
                new XAttribute("filename", invoice.InvoiceNumber + ".xslt"), stylesheetBase64)));

    private static XElement Line(InvoiceLine line, Invoice invoice, decimal withheld) => Cac("InvoiceLine",
        Cbc("ID", line.LineNumber),
        new XElement(Basic + "InvoicedQuantity", new XAttribute("unitCode", line.UnitCode), line.Quantity.ToString("0.####", Invariant)),
        Amount("LineExtensionAmount", line.LineExtensionAmount),
        line.DiscountAmount > 0m
            ? Cac("AllowanceCharge", Cbc("ChargeIndicator", "false"),
                Cbc("MultiplierFactorNumeric", (line.DiscountRate / 100m).ToString("0.####", Invariant)),
                Amount("Amount", line.DiscountAmount),
                Amount("BaseAmount", line.LineExtensionAmount + line.DiscountAmount))
            : null,
        TaxTotal([line], invoice),
        WithholdingTotal(invoice, line.VatAmount, withheld),
        Cac("Item", Cbc("Name", line.ItemName)),
        Cac("Price", Amount("PriceAmount", line.UnitPrice, "0.0000")));

    private static XElement TaxTotal(IEnumerable<InvoiceLine> lines, Invoice invoice)
    {
        var rates = lines.GroupBy(line => line.VatRate).OrderBy(group => group.Key)
            .Select(group => (Rate: group.Key, Net: group.Sum(line => line.LineExtensionAmount), Vat: group.Sum(line => line.VatAmount)))
            .ToArray();
        return Cac("TaxTotal", Amount("TaxAmount", rates.Sum(rate => rate.Vat)),
            rates.Select(rate => Cac("TaxSubtotal",
                Amount("TaxableAmount", rate.Net), Amount("TaxAmount", rate.Vat),
                Cbc("Percent", rate.Rate.ToString("0.##", Invariant)),
                Cac("TaxCategory",
                    invoice.Kind == InvoiceKind.Exemption ? Optional("TaxExemptionReasonCode", invoice.VatTreatmentCode) : null,
                    invoice.Kind == InvoiceKind.Exemption ? Optional("TaxExemptionReason",
                        InvoiceVariants.Exemptions.SingleOrDefault(code => code.Code == invoice.VatTreatmentCode)?.Name) : null,
                    Cac("TaxScheme", Cbc("Name", "KDV"), Cbc("TaxTypeCode", "0015"))))));
    }

    private static XElement? WithholdingTotal(Invoice invoice, decimal vat, decimal withheld) =>
        invoice.Kind != InvoiceKind.Withholding || invoice.VatTreatmentCode is null || withheld == 0m
            ? null
            : Cac("WithholdingTaxTotal", Amount("TaxAmount", withheld),
                Cac("TaxSubtotal", Amount("TaxableAmount", vat), Amount("TaxAmount", withheld),
                    Cbc("Percent", invoice.WithholdingPercent.ToString("0.##", Invariant)),
                    Cac("TaxCategory", Cac("TaxScheme",
                        Cbc("Name", InvoiceVariants.Withholding.Single(code => code.Code == invoice.VatTreatmentCode).Name),
                        Cbc("TaxTypeCode", invoice.VatTreatmentCode)))));

    private static XElement Party(InvoiceParty party) => Cac("Party",
        Identification(party),
        party.TaxIdType == TaxIdType.Vkn ? Cac("PartyName", Cbc("Name", party.Title)) : null,
        Address(party),
        string.IsNullOrWhiteSpace(party.TaxOffice) ? null : Cac("PartyTaxScheme", Cac("TaxScheme", Cbc("Name", party.TaxOffice))),
        string.IsNullOrWhiteSpace(party.Phone) && string.IsNullOrWhiteSpace(party.Email) ? null :
            Cac("Contact", Optional("Telephone", party.Phone), Optional("ElectronicMail", party.Email)),
        party.TaxIdType == TaxIdType.Tckn
            ? Cac("Person", Cbc("FirstName", party.FirstName ?? ""), Cbc("FamilyName", party.LastName ?? ""))
            : null);

    private static XElement Address(InvoiceParty party) => Cac("PostalAddress",
        Cbc("StreetName", party.Address), Cbc("CitySubdivisionName", party.District),
        Cbc("CityName", party.City), Cac("Country", Cbc("Name", party.Country)));

    private static XElement Identification(InvoiceParty party) => Cac("PartyIdentification", TaxId(party));
    private static XElement TaxId(InvoiceParty party) => new(Basic + "ID",
        new XAttribute("schemeID", party.TaxIdType == TaxIdType.Tckn ? "TCKN" : "VKN"), party.TaxNumber);
    private static XElement Cbc(string element, object value) => new(Basic + element, value);
    private static XElement Cac(string element, params object?[] content) => new(Aggregate + element, content);
    private static XElement? Optional(string element, string? value) => string.IsNullOrWhiteSpace(value) ? null : Cbc(element, value);
    private static XElement Amount(string name, decimal value, string format = "0.00") =>
        new(Basic + name, new XAttribute("currencyID", Currency), value.ToString(format, Invariant));
    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", Invariant);
}
