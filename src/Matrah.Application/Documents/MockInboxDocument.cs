using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Matrah.Domain.Accounting;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;

namespace Matrah.Application.Documents;

internal static class MockInboxDocument
{
    private static readonly XNamespace Cbc = UblInvoiceBuilder.Basic;
    private static readonly XNamespace Cac = UblInvoiceBuilder.Aggregate;
    internal const string ResponseNamespace = "urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly InvoiceParty Supplier = new(MockTaxpayerDirectory.SupplierTaxNumber, TaxIdType.Vkn,
        MockTaxpayerDirectory.SupplierTitle, null, null, "Demo tedarik adresi", "Çankaya", "Ankara", "Türkiye", "Demo", null, null);

    internal static MockIncomingInvoice Create(Guid requestId, Company company, Product product, string number, DateTime now, string stylesheet)
    {
        const decimal quantity = 2m;
        var price = Math.Max(1m, product.UnitPrice);
        var total = InvoiceCalculator.Calculate([new LinePrice(quantity, price, 0m, product.VatRate)])[0];
        var invoice = new Invoice
        {
            CompanyId = company.Id, AccountId = company.Id, IssueDate = DateOnly.FromDateTime(now),
            InvoiceNumber = number, Ettn = Guid.NewGuid(), Status = InvoiceStatus.Finalized,
            TaxExclusiveAmount = total.Net, TotalVatAmount = total.Vat, PayableAmount = total.Net + total.Vat,
            Profile = InvoiceProfile.Commercial, Notes = "Mock GİB gelen kutusu örneği."
        };
        invoice.Lines.Add(new InvoiceLine
        {
            InvoiceId = invoice.Id, LineNumber = 1, ProductId = product.Id, ItemName = product.Name,
            UnitCode = product.UnitCode, Quantity = quantity, UnitPrice = price, VatRate = product.VatRate,
            LineExtensionAmount = total.Net, VatAmount = total.Vat
        });
        var customer = new InvoiceParty(company.TaxNumber, company.TaxIdType, company.Title, company.FirstName, company.LastName,
            company.Address, company.District, company.City, company.Country, company.TaxOffice, company.Email, company.Phone);
        var xml = UblInvoiceBuilder.Build(invoice, new(Supplier, customer), stylesheet);

        // Populate the inbox from the received XML, not from fields on the request.
        var root = Read(xml).Root!;
        var supplier = root.Element(Cac + "AccountingSupplierParty")!.Element(Cac + "Party")!;
        var line = root.Element(Cac + "InvoiceLine")!;
        return new MockIncomingInvoice
        {
            CompanyId = company.Id, RequestId = requestId, InvoiceXml = xml,
            InvoiceNumber = root.Element(Cbc + "ID")!.Value, Ettn = Guid.Parse(root.Element(Cbc + "UUID")!.Value),
            IssueDate = DateOnly.ParseExact(root.Element(Cbc + "IssueDate")!.Value, "yyyy-MM-dd", Invariant),
            ReceivedAtUtc = now, ReplyByUtc = now.AddDays(8),
            SupplierTaxNumber = supplier.Element(Cac + "PartyIdentification")!.Element(Cbc + "ID")!.Value,
            SupplierTitle = supplier.Element(Cac + "PartyName")!.Element(Cbc + "Name")!.Value,
            ProductId = product.Id, ProductName = line.Element(Cac + "Item")!.Element(Cbc + "Name")!.Value,
            Quantity = decimal.Parse(line.Element(Cbc + "InvoicedQuantity")!.Value, Invariant),
            PayableAmount = decimal.Parse(root.Element(Cac + "LegalMonetaryTotal")!.Element(Cbc + "PayableAmount")!.Value, Invariant)
        };
    }

    internal static string Reply(MockIncomingInvoice invoice, string responseNumber, bool accept, string? reason, DateTime now)
    {
        var source = Read(invoice.InvoiceXml).Root!;
        var sender = source.Element(Cac + "AccountingCustomerParty")!.Element(Cac + "Party")!;
        var receiver = source.Element(Cac + "AccountingSupplierParty")!.Element(Cac + "Party")!;
        var responseId = Guid.NewGuid().ToString("D");
        XNamespace app = ResponseNamespace;

        var response = new XDocument(new XElement(app + "ApplicationResponse",
            new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            new XAttribute(XNamespace.Xmlns + "cac", Cac),
            new XElement(Cbc + "UBLVersionID", "2.1"),
            new XElement(Cbc + "CustomizationID", "TR1.2.1"),
            new XElement(Cbc + "ProfileID", "TICARIFATURA"),
            new XElement(Cbc + "ID", responseNumber),
            new XElement(Cbc + "UUID", responseId),
            new XElement(Cbc + "IssueDate", now.ToString("yyyy-MM-dd", Invariant)),
            new XElement(Cbc + "Note", "MatrahDesk imzasız Mock GİB uygulama yanıtı."),
            new XElement(Cac + "SenderParty", sender.Elements()),
            new XElement(Cac + "ReceiverParty", receiver.Elements()),
            new XElement(Cac + "DocumentResponse",
                new XElement(Cac + "Response",
                    new XElement(Cbc + "ReferenceID", invoice.Ettn.ToString("D")),
                    new XElement(Cbc + "ResponseCode", accept ? "KABUL" : "RED"),
                    new XElement(Cbc + "Description", reason ?? (accept ? "Mock ticari fatura kabul edildi." : "Mock ticari fatura reddedildi."))),
                new XElement(Cac + "DocumentReference",
                    new XElement(Cbc + "ID", invoice.InvoiceNumber),
                    new XElement(Cbc + "IssueDate", invoice.IssueDate.ToString("yyyy-MM-dd", Invariant)),
                    new XElement(Cbc + "DocumentTypeCode", "INVOICE")))));
        return UblInvoiceBuilder.WriteXml(response);
    }

    private static XDocument Read(string xml)
    {
        using var text = new StringReader(xml);
        using var reader = XmlReader.Create(text, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }
}
