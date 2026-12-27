using Matrah.Domain.Enums;

namespace Matrah.Application.DTOs.Company;

public sealed record CompanyProfileResponse(
    Guid Id,
    string TaxNumber,
    TaxIdType TaxIdType,
    string Title,
    string? FirstName,
    string? LastName,
    string TaxOffice,
    string? MersisNo,
    string? TradeRegistryNo,
    string Address,
    string District,
    string City,
    string Country,
    string? Email,
    string? Phone,
    string? Website,
    string? Iban,
    string? GibAlias,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record UpdateCompanyProfileRequest(
    string Title,
    string TaxOffice,
    string Address,
    string District,
    string City,
    string? FirstName,
    string? LastName,
    string? MersisNo,
    string? TradeRegistryNo,
    string? Email,
    string? Phone,
    string? Website,
    string? Iban,
    string? GibAlias);
