using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using Matrah.Application.Documents;
using Matrah.Domain.Accounting;

namespace Matrah.Infrastructure.Documents;

internal sealed class UblXmlInspection(XElement root)
{
    private static readonly XNamespace Cbc = UblInvoiceBuilder.Basic;
    private static readonly XNamespace Cac = UblInvoiceBuilder.Aggregate;

    internal string? QrJson()
    {
        var totals = root.Element(Cac + "LegalMonetaryTotal");
        var data = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["vkntckn"] = PartyTaxId("AccountingSupplierParty"),
            ["avkntckn"] = PartyTaxId("AccountingCustomerParty"),
            ["senaryo"] = Value(root, "ProfileID"),
            ["tip"] = Value(root, "InvoiceTypeCode"),
            ["tarih"] = Value(root, "IssueDate"),
            ["no"] = Value(root, "ID"),
            ["ettn"] = Value(root, "UUID"),
            ["parabirimi"] = Value(root, "DocumentCurrencyCode"),
            ["malhizmettoplam"] = Value(totals, "LineExtensionAmount"),
            ["vergidahil"] = Value(totals, "TaxInclusiveAmount"),
            ["odenecek"] = Value(totals, "PayableAmount")
        };
        if (data.Values.Any(value => string.IsNullOrWhiteSpace(value) || value.Length > 100))
            return null;

        var taxes = root.Elements(Cac + "TaxTotal").SelectMany(total => total.Elements(Cac + "TaxSubtotal"));
        foreach (var group in taxes.GroupBy(row => Number(row, "Percent")).Take(25))
        {
            var percent = group.Key.ToString("0.##", CultureInfo.InvariantCulture);
            data[$"kdvmatrah({percent})"] = group.Sum(row => Number(row, "TaxableAmount")).ToString("0.00", CultureInfo.InvariantCulture);
            data[$"hesaplanankdv({percent})"] = group.Sum(row => Number(row, "TaxAmount")).ToString("0.00", CultureInfo.InvariantCulture);
        }
        return JsonSerializer.Serialize(data);
    }

    internal void AddBusinessIssues(List<InvoiceSchemaIssue> issues)
    {
        var lines = root.Elements(Cac + "InvoiceLine").ToArray();
        var totals = root.Element(Cac + "LegalMonetaryTotal");
        var net = Number(totals, "TaxExclusiveAmount");
        var gross = Number(totals, "TaxInclusiveAmount");
        var vat = root.Elements(Cac + "TaxTotal").Sum(tax => Number(tax, "TaxAmount"));
        var withheld = root.Elements(Cac + "WithholdingTaxTotal").Sum(tax => Number(tax, "TaxAmount"));
        var type = Value(root, "InvoiceTypeCode");

        if (Number(root, "LineCountNumeric") != lines.Length || net != lines.Sum(line => Number(line, "LineExtensionAmount")) ||
            Number(totals, "LineExtensionAmount") != net || gross != net + vat ||
            Number(totals, "PayableAmount") != gross - withheld)
            issues.Add(new(0, 0, "Fatura satırı, matrah, KDV veya ödenecek tutar toplamları tutarsız."));

        if (type == "TEVKIFAT" &&
            (!DateOnly.TryParseExact(Value(root, "IssueDate"), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var issueDate) || InvoiceVariants.WithholdingLimit(issueDate.Year) is not { } limit ||
             gross <= limit || withheld <= 0m || withheld > vat))
            issues.Add(new(0, 0, "Demo tevkifat faturasında yıl sınırı veya tevkifat tutarı geçersiz."));

        if (type == "ISTISNA" && (vat != 0m || !root.Descendants(Cbc + "TaxExemptionReasonCode").Any()))
            issues.Add(new(0, 0, "İstisna faturası sıfır KDV ve istisna kodu içermelidir."));
        if (type == "IADE" && !root.Descendants(Cac + "InvoiceDocumentReference").Any())
            issues.Add(new(0, 0, "İade faturası kaynak fatura referansı içermelidir."));
        if (Value(root, "ProfileID") == "EARSIVFATURA" &&
            !root.Elements(Cac + "AdditionalDocumentReference").Any(reference => Value(reference, "DocumentTypeCode") == "SendingType"))
            issues.Add(new(0, 0, "e-Arşiv faturası gönderim tipi içermelidir."));
    }

    private string? PartyTaxId(string kind) =>
        Value(root.Element(Cac + kind)?.Element(Cac + "Party")?.Element(Cac + "PartyIdentification"), "ID");
    private static string? Value(XElement? element, string name) => element?.Element(Cbc + name)?.Value;
    private static decimal Number(XElement? element, string name) =>
        decimal.TryParse(Value(element, name), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var value) && value is > -1_000_000_000_000_000_000m and < 1_000_000_000_000_000_000m
            ? value : 0m;
}
