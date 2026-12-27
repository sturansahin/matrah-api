using System.ComponentModel.DataAnnotations;
using Matrah.Api.Extensions;
using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Application.Services;
using Matrah.Domain.Enums;
using Matrah.Domain.Entities;
using Matrah.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Route("api/v1/accounts")]
[Authorize(Policy = "AccountingTenant")]
public sealed class AccountsController(AccountingCatalogService service, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet]
    public Task<Page<AccountDto>> List(string? search, bool includeInactive = false,
        [Range(1, 100_000)] int page = 1, [Range(1, 100)] int pageSize = 30, CancellationToken ct = default) =>
        service.ListAccountsAsync(tenant.CompanyId!.Value, search, includeInactive, page, pageSize, ct);

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        (await service.GetAccountAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Create(AccountRequest request, CancellationToken ct)
    {
        var result = await service.SaveAccountAsync(tenant.CompanyId!.Value, null, request, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : result.ToActionResult(HttpContext);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Update(Guid id, AccountRequest request, CancellationToken ct) =>
        (await service.SaveAccountAsync(tenant.CompanyId!.Value, id, request, ct)).ToActionResult(HttpContext);

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        (await service.DeactivateAccountAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpGet("check-taxpayer/{taxNo}")]
    public IActionResult CheckMockTaxpayer(string taxNo)
    {
        var tax = TaxNumber.Create(taxNo);
        if (tax.IsFailure) return tax.ToActionResult(HttpContext);
        var number = tax.Value.Value;
        return Ok(new
        {
            taxNumber = number,
            isMockTaxpayer = MockTaxpayerDirectory.IsRegistered(number),
            mockGibAlias = MockTaxpayerDirectory.Alias(number),
            suggestedProfile = MockTaxpayerDirectory.IsRegistered(number) ? "TEMELFATURA" : "EARSIVFATURA"
        });
    }

    [HttpGet("{id:guid}/statement")]
    [ProducesResponseType(typeof(StatementDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Statement(Guid id, DateOnly? from, DateOnly? to, CancellationToken ct) =>
        (await service.GetStatementAsync(tenant.CompanyId!.Value, id, from, to, ct)).ToActionResult(HttpContext);
}
