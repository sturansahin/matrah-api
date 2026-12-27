using System.Text;
using Matrah.Api.Extensions;
using Matrah.Application.Abstractions;
using Matrah.Application.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Route("api/v1/invoices/{id:guid}")]
[Authorize(Policy = "AccountingTenant")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InvoiceDocumentsController(InvoiceDocumentService service, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet("document")]
    [ProducesResponseType(typeof(InvoiceDocument), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocument(Guid id, Guid? templateId, CancellationToken ct) =>
        (await service.GetAsync(tenant.CompanyId!.Value, id, ct, templateId)).ToActionResult(HttpContext);

    [HttpGet("xml")]
    [Produces("application/xml")]
    public async Task<IActionResult> DownloadXml(Guid id, CancellationToken ct)
    {
        var result = await service.GetAsync(tenant.CompanyId!.Value, id, ct);
        return result.IsSuccess
            ? File(Encoding.UTF8.GetBytes(result.Value.Xml), "application/xml; charset=utf-8", result.Value.InvoiceNumber + ".xml")
            : result.ToActionResult(HttpContext);
    }
}
