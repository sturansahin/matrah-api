using System.ComponentModel.DataAnnotations;
using Matrah.Api.Extensions;
using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Application.Services;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Route("api/v1/invoices")]
[Authorize(Policy = "AccountingTenant")]
public sealed class InvoicesController(SalesInvoiceService service, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet]
    public Task<Page<InvoiceDto>> List(Guid? accountId, InvoiceStatus? status,
        [Range(1, 100_000)] int page = 1, [Range(1, 100)] int pageSize = 30, CancellationToken ct = default) =>
        service.ListAsync(tenant.CompanyId!.Value, accountId, status, page, pageSize, ct);

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        (await service.GetAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Create(InvoiceRequest request, CancellationToken ct)
    {
        var result = await service.SaveDraftAsync(tenant.CompanyId!.Value, null, request, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : result.ToActionResult(HttpContext);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Update(Guid id, InvoiceRequest request, CancellationToken ct) =>
        (await service.SaveDraftAsync(tenant.CompanyId!.Value, id, request, ct)).ToActionResult(HttpContext);

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        (await service.DeleteDraftAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost("{id:guid}/finalize")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> FinalizeInvoice(Guid id, CancellationToken ct) =>
        (await service.FinalizeAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);
}
