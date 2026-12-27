using Matrah.Application.Documents;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Entities;
using Matrah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Infrastructure.Documents;

internal sealed class CompanyDashboardStore(MatrahDbContext db) : ICompanyDashboard
{
    public async Task<CompanyDashboard> SummaryAsync(Guid company, DateOnly today, CancellationToken ct)
    {
        var month = new DateOnly(today.Year, today.Month, 1);
        var start = month.AddMonths(-5);
        var end = month.AddMonths(1);
        var invoices = Finalized(company);
        var totals = await invoices.Where(row => row.IssueDate >= start && row.IssueDate < end)
            .GroupBy(row => new { row.IssueDate.Year, row.IssueDate.Month })
            .Select(group => new
            {
                group.Key.Year, group.Key.Month,
                Revenue = group.Sum(row => row.Kind == InvoiceKind.Return ? -row.TaxExclusiveAmount : row.TaxExclusiveAmount),
                Vat = group.Sum(row => row.Kind == InvoiceKind.Return ? -row.TotalVatAmount : row.TotalVatAmount)
            }).ToListAsync(ct);
        var months = Enumerable.Range(0, 6).Select(index =>
        {
            var date = start.AddMonths(index);
            var total = totals.Find(row => row.Year == date.Year && row.Month == date.Month);
            return new DashboardMonth(FormattableString.Invariant($"{date.Year:D4}-{date.Month:D2}"), total?.Revenue ?? 0m, total?.Vat ?? 0m);
        }).ToArray();
        var overdue = await invoices.Where(row => row.DueDate < today && row.Kind != InvoiceKind.Return && !row.ReturnFinalized &&
            row.PayableAmount > row.PaidAmount).SumAsync(row => row.PayableAmount - row.PaidAmount, ct);
        var outbox = await db.Set<MockGibEnvelope>().CountAsync(row => row.CompanyId == company && row.StatusCode != 1300, ct);
        var inbox = await db.Set<MockIncomingInvoice>().CountAsync(row => row.CompanyId == company && row.Status == MockIncomingStatus.Pending, ct);
        var current = months[^1];
        return new CompanyDashboard(current.Month, current.Revenue, current.Vat, overdue, outbox, inbox, months);
    }

    public async Task<Page<MonthlyInvoiceExport>> ExportMonthAsync(Guid company, DateOnly month, int page, int size, CancellationToken ct)
    {
        var end = month.AddMonths(1);
        var invoices = Finalized(company)
            .Where(row => row.IssueDate >= month && row.IssueDate < end && row.InvoiceNumber != null)
            .Select(row => new { row.IssueDate, row.Id, InvoiceNumber = row.InvoiceNumber!, Incoming = false })
            .Concat(db.Set<MockIncomingInvoice>().AsNoTracking()
                .Where(row => row.CompanyId == company && row.IssueDate >= month && row.IssueDate < end)
                .Select(row => new { row.IssueDate, row.Id, row.InvoiceNumber, Incoming = true }))
            .OrderBy(row => row.IssueDate).ThenBy(row => row.Id);
        var total = await invoices.CountAsync(ct);
        var rows = await invoices.Skip((page - 1) * size).Take(size).Select(row => new MonthlyInvoiceExport(row.Id, row.InvoiceNumber, row.Incoming))
            .ToListAsync(ct);
        return new(rows, total, page, size);
    }

    private IQueryable<Invoice> Finalized(Guid company) =>
        db.Set<Invoice>().AsNoTracking().Where(row => row.CompanyId == company && row.Status == InvoiceStatus.Finalized);
}
