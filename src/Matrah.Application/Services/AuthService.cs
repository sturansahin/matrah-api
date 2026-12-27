using FluentValidation;
using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Auth;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;
using Matrah.Domain.ValueObjects;

namespace Matrah.Application.Services;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterCompanyAsync(RegisterCompanyRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken ct = default);
    Task<Result> LogoutAsync(LogoutRequest request, CancellationToken ct = default);
    Task<Result<AuthUserDto>> GetCurrentUserAsync(CancellationToken ct = default);
}

public sealed class AuthService(
    IUnitOfWork unitOfWork,
    IJwtTokenService jwtTokenService,
    IPasswordHasherService passwordHasher,
    ICurrentTenantService currentTenant,
    IValidator<RegisterCompanyRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<RefreshTokenRequest> refreshValidator) : IAuthService
{
    public async Task<Result<AuthResponse>> RegisterCompanyAsync(
        RegisterCompanyRequest request,
        CancellationToken ct = default)
    {
        var validation = await registerValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<AuthResponse>.Failure(
                DomainError.Validation("Validation.Failed", validation.Errors[0].ErrorMessage));
        }

        var taxNumberResult = TaxNumber.Create(request.TaxNumber);
        if (taxNumberResult.IsFailure)
            return Result<AuthResponse>.Failure(taxNumberResult.Error!);

        var normalizedEmail = request.AdminEmail.Trim().ToLowerInvariant();

        if (await unitOfWork.Companies.ExistsByTaxNumberAsync(taxNumberResult.Value.Value, ct))
        {
            return Result<AuthResponse>.Failure(
                DomainError.Conflict("Company.TaxNumberExists", "Bu VKN/TCKN ile kayıtlı bir şirket zaten mevcut."));
        }

        if (await unitOfWork.Users.ExistsByEmailIgnoreFiltersAsync(normalizedEmail, ct))
        {
            return Result<AuthResponse>.Failure(
                DomainError.Conflict("User.EmailExists", "Bu e-posta adresi zaten kullanılıyor."));
        }

        var companyResult = Company.Create(
            taxNumberResult.Value,
            request.CompanyTitle,
            request.TaxOffice,
            request.Address,
            request.District,
            request.City,
            request.FirstName,
            request.LastName,
            request.CompanyEmail,
            request.Phone);

        if (companyResult.IsFailure)
            return Result<AuthResponse>.Failure(companyResult.Error!);

        var company = companyResult.Value;
        var adminUser = User.Create(company.Id, request.AdminFullName, normalizedEmail, string.Empty, UserRoles.Admin);
        adminUser.SetPasswordHash(passwordHasher.HashPassword(adminUser, request.Password));

        var tokens = jwtTokenService.GenerateTokenPair(adminUser);
        adminUser.SetRefreshToken(tokens.RefreshTokenHash, tokens.RefreshTokenExpiresAtUtc);

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await unitOfWork.Companies.AddAsync(company, token);
            await unitOfWork.Users.AddAsync(adminUser, token);
            await unitOfWork.SaveChangesAsync(token);
        }, ct);

        return Result<AuthResponse>.Success(ToAuthResponse(tokens, adminUser, company));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var validation = await loginValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<AuthResponse>.Failure(
                DomainError.Validation("Validation.Failed", validation.Errors[0].ErrorMessage));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await unitOfWork.Users.FindByEmailIgnoreFiltersAsync(normalizedEmail, ct);

        if (user is null || !user.IsActive || !passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            return Result<AuthResponse>.Failure(
                DomainError.Unauthorized("Auth.InvalidCredentials", "E-posta veya şifre hatalı."));
        }

        var company = await unitOfWork.Companies.GetByIdAsync(user.CompanyId, ct);
        if (company is null)
        {
            return Result<AuthResponse>.Failure(
                DomainError.Unauthorized("Auth.CompanyNotFound", "Kullanıcıya bağlı şirket kaydı bulunamadı."));
        }

        var tokens = jwtTokenService.GenerateTokenPair(user);
        user.SetRefreshToken(tokens.RefreshTokenHash, tokens.RefreshTokenExpiresAtUtc);
        await unitOfWork.SaveChangesAsync(ct);

        return Result<AuthResponse>.Success(ToAuthResponse(tokens, user, company));
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var validation = await refreshValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<AuthResponse>.Failure(
                DomainError.Validation("Validation.Failed", "Refresh token gereklidir."));
        }

        var incomingHash = jwtTokenService.HashRefreshToken(request.RefreshToken);
        var user = await unitOfWork.Users.FindByRefreshTokenHashIgnoreFiltersAsync(incomingHash, ct);

        if (user is null || !user.HasValidRefreshToken(incomingHash, DateTime.UtcNow))
        {
            return Result<AuthResponse>.Failure(
                DomainError.Unauthorized("Auth.InvalidRefreshToken", "Oturum süresi dolmuş veya geçersiz. Lütfen tekrar giriş yapın."));
        }

        var company = await unitOfWork.Companies.GetByIdAsync(user.CompanyId, ct);
        if (company is null)
        {
            return Result<AuthResponse>.Failure(
                DomainError.Unauthorized("Auth.CompanyNotFound", "Şirket kaydı bulunamadı."));
        }

        // Token rotation: her yenilemede eski refresh token geçersiz kılınır
        var tokens = jwtTokenService.GenerateTokenPair(user);
        user.SetRefreshToken(tokens.RefreshTokenHash, tokens.RefreshTokenExpiresAtUtc);
        await unitOfWork.SaveChangesAsync(ct);

        return Result<AuthResponse>.Success(ToAuthResponse(tokens, user, company));
    }

    public async Task<Result> LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        User? user = null;

        if (currentTenant.UserId.HasValue)
        {
            user = await unitOfWork.Users.GetByIdAsync(currentTenant.UserId.Value, ct);
        }
        else if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = jwtTokenService.HashRefreshToken(request.RefreshToken);
            user = await unitOfWork.Users.FindByRefreshTokenHashIgnoreFiltersAsync(hash, ct);
        }

        if (user is not null)
        {
            user.RevokeRefreshToken();
            await unitOfWork.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<Result<AuthUserDto>> GetCurrentUserAsync(CancellationToken ct = default)
    {
        if (!currentTenant.UserId.HasValue || !currentTenant.CompanyId.HasValue)
            return Result<AuthUserDto>.Failure(DomainError.Unauthorized("Auth.Unauthenticated", "Oturum bulunamadı."));

        var user = await unitOfWork.Users.GetByIdAsync(currentTenant.UserId.Value, ct);
        var company = await unitOfWork.Companies.GetByIdAsync(currentTenant.CompanyId.Value, ct);

        if (user is null || company is null || !user.IsActive)
            return Result<AuthUserDto>.Failure(DomainError.Unauthorized("Auth.UserNotFound", "Aktif kullanıcı bulunamadı."));

        return Result<AuthUserDto>.Success(MapUser(user, company));
    }

    private static AuthResponse ToAuthResponse(TokenPair tokens, User user, Company company) =>
        new(
            tokens.AccessToken,
            tokens.AccessTokenExpiresAtUtc,
            tokens.RefreshToken,
            tokens.RefreshTokenExpiresAtUtc,
            MapUser(user, company));

    private static AuthUserDto MapUser(User user, Company company) =>
        new(
            user.Id,
            company.Id,
            company.Title,
            company.TaxNumber,
            company.TaxIdType,
            user.FullName,
            user.Email,
            user.Role);
}
