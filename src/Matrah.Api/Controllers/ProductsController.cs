using System.ComponentModel.DataAnnotations;
using Matrah.Api.Extensions;
using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Application.Services;
using Matrah.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Route("api/v1/products")]
[Authorize(Policy = "AccountingTenant")]
public sealed class ProductsController(AccountingCatalogService service, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet]
    public Task<Page<ProductDto>> List(string? search, bool includeInactive = false,
        [Range(1, 100_000)] int page = 1, [Range(1, 100)] int pageSize = 30, CancellationToken ct = default) =>
        service.ListProductsAsync(tenant.CompanyId!.Value, search, includeInactive, page, pageSize, ct);

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        (await service.GetProductAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Create(ProductRequest request, CancellationToken ct)
    {
        var result = await service.SaveProductAsync(tenant.CompanyId!.Value, null, request, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : result.ToActionResult(HttpContext);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Update(Guid id, ProductRequest request, CancellationToken ct) =>
        (await service.SaveProductAsync(tenant.CompanyId!.Value, id, request, ct)).ToActionResult(HttpContext);

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        (await service.DeactivateProductAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);
}
