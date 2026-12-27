using Matrah.Domain.Common;

namespace Matrah.Domain.Entities;

public sealed class User : BaseEntity
{
    private User() { } // EF Core

    public Guid CompanyId { get; private set; }
    public Company Company { get; private set; } = null!;

    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public string? RefreshTokenHash { get; private set; }
    public DateTime? RefreshTokenExpiresAtUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static User Create(Guid companyId, string fullName, string email, string passwordHash, string role)
    {
        return new User
        {
            CompanyId = companyId,
            FullName = fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            Role = role,
            IsActive = true
        };
    }

    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetRefreshToken(string refreshTokenHash, DateTime expiresAtUtc)
    {
        RefreshTokenHash = refreshTokenHash;
        RefreshTokenExpiresAtUtc = expiresAtUtc;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RevokeRefreshToken()
    {
        RefreshTokenHash = null;
        RefreshTokenExpiresAtUtc = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public bool HasValidRefreshToken(string refreshTokenHash, DateTime utcNow) =>
        IsActive
        && !string.IsNullOrEmpty(RefreshTokenHash)
        && string.Equals(RefreshTokenHash, refreshTokenHash, StringComparison.Ordinal)
        && RefreshTokenExpiresAtUtc.HasValue
        && RefreshTokenExpiresAtUtc.Value > utcNow;
}
