using FluentValidation;
using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Company;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;

namespace Matrah.Application.Services;

public interface ICompanyService
{
    Task<Result<CompanyProfileResponse>> GetProfileAsync(CancellationToken ct = default);
    Task<Result<CompanyProfileResponse>> UpdateProfileAsync(UpdateCompanyProfileRequest request, CancellationToken ct = default);
}

public sealed class CompanyService(
    IUnitOfWork unitOfWork,
    ICurrentTenantService currentTenant,
    IValidator<UpdateCompanyProfileRequest> validator) : ICompanyService
{
    public async Task<Result<CompanyProfileResponse>> GetProfileAsync(CancellationToken ct = default)
    {
        if (!currentTenant.CompanyId.HasValue)
            return Result<CompanyProfileResponse>.Failure(DomainError.Unauthorized("Auth.Unauthenticated", "Oturum bulunamadı."));

        var company = await unitOfWork.Companies.GetByIdAsync(currentTenant.CompanyId.Value, ct);
        if (company is null)
            return Result<CompanyProfileResponse>.Failure(DomainError.NotFound("Company.NotFound", "Şirket bulunamadı."));

        return Result<CompanyProfileResponse>.Success(Map(company));
    }

    public async Task<Result<CompanyProfileResponse>> UpdateProfileAsync(
        UpdateCompanyProfileRequest request,
        CancellationToken ct = default)
    {
        if (!currentTenant.CompanyId.HasValue)
            return Result<CompanyProfileResponse>.Failure(DomainError.Unauthorized("Auth.Unauthenticated", "Oturum bulunamadı."));

        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<CompanyProfileResponse>.Failure(
                DomainError.Validation("Validation.Failed", validation.Errors[0].ErrorMessage));
        }

        var company = await unitOfWork.Companies.GetByIdAsync(currentTenant.CompanyId.Value, ct);
        if (company is null)
            return Result<CompanyProfileResponse>.Failure(DomainError.NotFound("Company.NotFound", "Şirket bulunamadı."));

        var updateResult = company.UpdateProfile(
            request.Title,
            request.TaxOffice,
            request.Address,
            request.District,
            request.City,
            request.FirstName,
            request.LastName,
            request.MersisNo,
            request.TradeRegistryNo,
            request.Email,
            request.Phone,
            request.Website,
            request.Iban,
            request.GibAlias);

        if (updateResult.IsFailure)
            return Result<CompanyProfileResponse>.Failure(updateResult.Error!);

        await unitOfWork.SaveChangesAsync(ct);
        return Result<CompanyProfileResponse>.Success(Map(company));
    }

    private static CompanyProfileResponse Map(Company c) =>
        new(
            c.Id,
            c.TaxNumber,
            c.TaxIdType,
            c.Title,
            c.FirstName,
            c.LastName,
            c.TaxOffice,
            c.MersisNo,
            c.TradeRegistryNo,
            c.Address,
            c.District,
            c.City,
            c.Country,
            c.Email,
            c.Phone,
            c.Website,
            c.Iban,
            c.GibAlias,
            c.CreatedAtUtc,
            c.UpdatedAtUtc);
}
