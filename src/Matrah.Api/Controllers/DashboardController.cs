using System.ComponentModel.DataAnnotations;
using Matrah.Application.Abstractions;
using Matrah.Application.Documents;
using Matrah.Application.DTOs.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Authorize(Policy = "AccountingTenant")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(ICompanyDashboard dashboard, ICurrentTenantService tenant) : ControllerBase
{
    [HttpGet("api/v1/dashboard/summary")]
    public Task<CompanyDashboard> Summary(CancellationToken ct) =>
        dashboard.SummaryAsync(tenant.CompanyId!.Value, DateOnly.FromDateTime(DateTime.UtcNow), ct);

    [HttpGet("api/v1/edocument/monthly-export")]
    public Task<Page<MonthlyInvoiceExport>> ExportMonth([Range(2000, 9998)] int year, [Range(1, 12)] int month,
        [Range(1, 50_000)] int page = 1, [Range(1, 100)] int pageSize = 50, CancellationToken ct = default) =>
        dashboard.ExportMonthAsync(tenant.CompanyId!.Value, new DateOnly(year, month, 1), page, pageSize, ct);
}
