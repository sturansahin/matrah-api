using Matrah.Domain.Entities;

namespace Matrah.Application.Abstractions;

public sealed record TokenPair(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    string RefreshTokenHash,
    DateTime RefreshTokenExpiresAtUtc);

public interface IJwtTokenService
{
    TokenPair GenerateTokenPair(User user);
    string HashRefreshToken(string refreshToken);
}

public interface IPasswordHasherService
{
    string HashPassword(User user, string plainPassword);
    bool VerifyPassword(User user, string passwordHash, string plainPassword);
}

public interface ICurrentTenantService
{
    Guid? CompanyId { get; }
    Guid? UserId { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}
