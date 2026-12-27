using Matrah.Api.Extensions;
using Matrah.Application.DTOs.Company;
using Matrah.Application.Services;
using Matrah.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Route("api/v1/company")]
[Authorize]
public sealed class CompanyController(ICompanyService companyService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CompanyProfileResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var result = await companyService.GetProfileAsync(ct);
        return result.ToActionResult(HttpContext);
    }

    [HttpPut]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(typeof(CompanyProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateCompanyProfileRequest request, CancellationToken ct)
    {
        var result = await companyService.UpdateProfileAsync(request, ct);
        return result.ToActionResult(HttpContext);
    }
}
