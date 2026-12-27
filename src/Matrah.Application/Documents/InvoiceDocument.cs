using Matrah.Domain.Common;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;

namespace Matrah.Application.Documents;

public sealed record InvoiceParty(
    string TaxNumber, TaxIdType TaxIdType, string Title, string? FirstName, string? LastName,
    string Address, string District, string City, string Country, string? TaxOffice, string? Email, string? Phone);

public sealed record InvoiceParties(InvoiceParty Supplier, InvoiceParty Customer)
{
    public static InvoiceParties Capture(Company company, Account account) => new(
        new(company.TaxNumber, company.TaxIdType, company.Title, company.FirstName, company.LastName,
            company.Address, company.District, company.City, company.Country, company.TaxOffice, company.Email, company.Phone),
        new(account.TaxNumber, account.TaxIdType, account.Title, account.FirstName, account.LastName,
            account.Address, account.District, account.City, account.Country, account.TaxOffice, account.Email, account.Phone));
}

public sealed record InvoiceSchemaIssue(int Line, int Column, string Message);
public sealed record InvoiceSchemaReport(string Status, string Message, IReadOnlyList<InvoiceSchemaIssue> Issues);
public sealed record InvoiceDocument(string InvoiceNumber, string Xml, string Html, InvoiceSchemaReport Validation, bool LegacyPartyData, string Profile, string InvoiceType);

public interface IInvoiceDocumentRenderer
{
    string StylesheetBase64 { get; }
    InvoiceSchemaReport Validate(string xml);
    InvoiceSchemaReport ValidateResponse(string xml);
    string Render(string xml, InvoicePreviewStyle? style = null);
    bool SupportsStylesheet(string stylesheet);
    Result<LocalInvoicePreview> PreviewLocal(string xml, InvoicePreviewStyle? style);
}
