using System.Globalization;
using System.Xml.Linq;
using Matrah.Application.Documents;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;
using Xunit;

namespace Matrah.UnitTests.Application;

public sealed class UblInvoiceBuilderTests
{
    [Fact]
    public void BuildsTurkishSalesInvoiceWithCapturedPartiesAndAmounts()
    {
        var invoice = new Invoice
        {
            IssueDate = new DateOnly(2026, 12, 1), InvoiceNumber = "MTR2026000000001",
            Ettn = Guid.NewGuid(), Status = InvoiceStatus.Finalized, TaxExclusiveAmount = 180,
            TotalVatAmount = 36, PayableAmount = 216, PaidAmount = 100, AllowanceTotalAmount = 20
        };
        invoice.Lines.Add(new InvoiceLine
        {
            LineNumber = 1, ItemName = "Demo <ürün> & hizmet", UnitCode = "C62",
            Quantity = 2, UnitPrice = 100, DiscountRate = 10, DiscountAmount = 20,
            LineExtensionAmount = 180, VatRate = 20, VatAmount = 36
        });
        var company = new InvoiceParty("9999900010", TaxIdType.Vkn, "Demo & Şirket", null, null,
            "Demo adres", "Çankaya", "Ankara", "Türkiye", null, null, null);
        var person = company with { TaxIdType = TaxIdType.Tckn, TaxNumber = "10000000100", FirstName = "Demo", LastName = "Alıcı" };

        var xml = UblInvoiceBuilder.Build(invoice, new(company, person), "PEhUTUw+");
        var doc = XDocument.Parse(xml);
        var cbc = UblInvoiceBuilder.Basic;
        var cac = UblInvoiceBuilder.Aggregate;

        Assert.Equal("TR1.2.1", doc.Root!.Element(cbc + "CustomizationID")!.Value);
        Assert.Equal("TEMELFATURA", doc.Root.Element(cbc + "ProfileID")!.Value);
        Assert.Equal("SATIS", doc.Root.Element(cbc + "InvoiceTypeCode")!.Value);
        Assert.Equal("Alıcı", doc.Root.Element(cac + "AccountingCustomerParty")!.Descendants(cbc + "FamilyName").Single().Value);
        Assert.Equal("216.00", doc.Root.Element(cac + "LegalMonetaryTotal")!.Element(cbc + "PayableAmount")!.Value);
        Assert.Equal("36.00", doc.Root.Element(cac + "TaxTotal")!.Element(cbc + "TaxAmount")!.Value);
        Assert.Equal("Demo <ürün> & hizmet", doc.Root.Element(cac + "InvoiceLine")!.Descendants(cbc + "Name").Last().Value);
        Assert.Equal("PEhUTUw+", doc.Descendants(cbc + "EmbeddedDocumentBinaryObject").Single().Value);
        Assert.Equal("TRY", doc.Root.Element(cac + "LegalMonetaryTotal")!.Element(cbc + "PayableAmount")!.Attribute("currencyID")!.Value);
        Assert.Equal("2", invoice.Lines.Single().Quantity.ToString(CultureInfo.InvariantCulture));
    }
}
