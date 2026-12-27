using Matrah.Api.Extensions;
using Matrah.Application.Abstractions;
using Matrah.Application.Documents;
using Matrah.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Authorize(Policy = "AccountingTenant")]
public sealed class InvoiceStudioController(InvoiceStudioService service, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet("api/v1/xslt-templates")]
    public Task<IReadOnlyList<XsltTemplateDto>> List(CancellationToken ct) => service.ListAsync(tenant.CompanyId!.Value, ct);

    [HttpPost("api/v1/xslt-templates")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Create(XsltTemplateRequest request, CancellationToken ct) =>
        (await service.SaveAsync(tenant.CompanyId!.Value, null, request, ct)).ToActionResult(HttpContext);

    [HttpPut("api/v1/xslt-templates/{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Update(Guid id, XsltTemplateRequest request, CancellationToken ct) =>
        (await service.SaveAsync(tenant.CompanyId!.Value, id, request, ct)).ToActionResult(HttpContext);

    [HttpDelete("api/v1/xslt-templates/{id:guid}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        (await service.DeleteAsync(tenant.CompanyId!.Value, id, ct)).ToActionResult(HttpContext);

    [HttpPost("api/v1/edocument/preview-raw-xml")]
    [RequestSizeLimit(8_000_000)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Preview(LocalInvoiceRequest request, CancellationToken ct) =>
        (await service.PreviewAsync(tenant.CompanyId!.Value, request, ct)).ToActionResult(HttpContext);
}
