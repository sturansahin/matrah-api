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
[Route("api/v1/payments")]
[Authorize(Policy = "AccountingTenant")]
public sealed class PaymentsController(PaymentService service, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet]
    public Task<Page<PaymentDto>> List(Guid? accountId,
        [Range(1, 100_000)] int page = 1, [Range(1, 100)] int pageSize = 30, CancellationToken ct = default) =>
        service.ListAsync(tenant.CompanyId!.Value, accountId, page, pageSize, ct);

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Record(PaymentRequest request, CancellationToken ct) =>
        (await service.RecordAsync(tenant.CompanyId!.Value, request, ct)).ToActionResult(HttpContext);
}
