using Matrah.Application.DTOs.Accounting;

namespace Matrah.Application.Documents;

public sealed record DashboardMonth(string Month, decimal Revenue, decimal Vat);
public sealed record CompanyDashboard(
    string Month, decimal Revenue, decimal Vat, decimal OverdueReceivables,
    int PendingOutbox, int PendingInbox, IReadOnlyList<DashboardMonth> Months);
public sealed record MonthlyInvoiceExport(Guid Id, string InvoiceNumber, bool Incoming);

public interface ICompanyDashboard
{
    Task<CompanyDashboard> SummaryAsync(Guid company, DateOnly today, CancellationToken ct);
    Task<Page<MonthlyInvoiceExport>> ExportMonthAsync(Guid company, DateOnly month, int page, int size, CancellationToken ct);
}
