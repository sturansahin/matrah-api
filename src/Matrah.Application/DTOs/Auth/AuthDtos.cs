using Matrah.Domain.Enums;

namespace Matrah.Application.DTOs.Auth;

public sealed record RegisterCompanyRequest(
    string TaxNumber,
    string CompanyTitle,
    string TaxOffice,
    string Address,
    string District,
    string City,
    string? FirstName,
    string? LastName,
    string? CompanyEmail,
    string? Phone,
    string AdminFullName,
    string AdminEmail,
    string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record AuthUserDto(
    Guid Id,
    Guid CompanyId,
    string CompanyTitle,
    string CompanyTaxNumber,
    TaxIdType CompanyTaxIdType,
    string FullName,
    string Email,
    string Role);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthUserDto User);
