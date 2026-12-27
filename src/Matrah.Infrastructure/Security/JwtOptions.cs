using System.ComponentModel.DataAnnotations;

namespace Matrah.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = "Matrah.Api";

    [Required]
    public string Audience { get; init; } = "Matrah.Clients";

    [Required]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey en az 32 karakter olmalıdır.")]
    public string SigningKey { get; init; } = string.Empty;

    [Range(5, 1440)]
    public int AccessTokenMinutes { get; init; } = 30;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 14;
}
