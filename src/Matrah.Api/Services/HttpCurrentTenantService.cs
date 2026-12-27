using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Matrah.Application.Abstractions;

namespace Matrah.Api.Services;

public sealed class HttpCurrentTenantService(IHttpContextAccessor httpContextAccessor) : ICurrentTenantService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? CompanyId
    {
        get
        {
            var value = Principal?.FindFirstValue("company_id");
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public Guid? UserId
    {
        get
        {
            var value = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role);
}
