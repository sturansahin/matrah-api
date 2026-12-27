using System.ComponentModel.DataAnnotations;
using System.Text;
using Matrah.Api.Extensions;
using Matrah.Application.Abstractions;
using Matrah.Application.Documents;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Route("api/v1/edocument")]
[Authorize(Policy = "AccountingTenant")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MockInboxController(MockInboxService service, ICurrentTenantService tenant) : ControllerBase
{
    private const string Writers = UserRoles.Admin + "," + UserRoles.Accountant;

    [HttpGet("inbox")]
    public Task<Page<MockInboxRow>> List([Range(1, 50_000)] int page = 1, [Range(1, 100)] int pageSize = 50,
        CancellationToken ct = default) => service.ListAsync(tenant.CompanyId!.Value, page, pageSize, ct);

    [HttpGet("inbox/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        (await service.GetAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost("sync-inbox")]
    [Authorize(Roles = Writers)]
    public async Task<IActionResult> Receive(MockInboxReceive request, CancellationToken ct) =>
        (await service.ReceiveAsync(tenant.CompanyId!.Value, request, ct)).ToActionResult(HttpContext);

    [HttpPost("inbox/{id:guid}/post")]
    [Authorize(Roles = Writers)]
    public async Task<IActionResult> Post(Guid id, CancellationToken ct) =>
        (await service.PostAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost("inbox/{id:guid}/respond")]
    [Authorize(Roles = Writers)]
    public async Task<IActionResult> Respond(Guid id, MockInboxReply reply, CancellationToken ct) =>
        (await service.RespondAsync(tenant.CompanyId!.Value, id, reply, ct)).ToActionResult(HttpContext);

    [HttpPost("inbox/{id:guid}/cancel")]
    [Authorize(Roles = Writers)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct) =>
        (await service.CancelAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpGet("inbox/{id:guid}/response.xml")]
    public async Task<IActionResult> ResponseXml(Guid id, CancellationToken ct)
    {
        var result = await service.GetAsync(tenant.CompanyId!.Value, id, ct);
        if (result.IsFailure) return result.ToActionResult(HttpContext);
        return result.Value.ResponseXml is { } xml
            ? File(Encoding.UTF8.GetBytes(xml), "application/xml; charset=utf-8", result.Value.Invoice.InvoiceNumber + "-yanit.xml")
            : NotFound();
    }
}
