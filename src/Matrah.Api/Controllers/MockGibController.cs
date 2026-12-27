using Matrah.Api.Extensions;
using Matrah.Application.Abstractions;
using Matrah.Application.Documents;
using Matrah.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Authorize(Policy = "AccountingTenant")]
public sealed class MockGibController(MockGibService service, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet("api/v1/edocument/mock/outbox")]
    public Task<IReadOnlyList<MockGibEnvelopeDto>> Outbox(CancellationToken ct) =>
        service.RecentAsync(tenant.CompanyId!.Value, ct);

    [HttpGet("api/v1/invoices/{id:guid}/gib-envelope")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        (await service.GetAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost("api/v1/invoices/{id:guid}/send-gib")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Send(Guid id, CancellationToken ct) =>
        (await service.SendAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost("api/v1/edocument/mock/advance-status/{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Advance(Guid id, MockGibAdvanceRequest request, CancellationToken ct) =>
        (await service.AdvanceAsync(tenant.CompanyId!.Value, id, request.ExpectedStatusCode, ct)).ToActionResult(HttpContext);
}
