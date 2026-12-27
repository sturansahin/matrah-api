using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Entities;
using Matrah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Infrastructure.Repositories;

internal sealed class AccountingStore(MatrahDbContext db, IUnitOfWork unitOfWork) : IAccountingStore
{
    public Task<Page<Account>> ListAccountsAsync(
        Guid companyId, string? search, bool includeInactive, int page, int size, CancellationToken ct)
    {
        var query = db.Set<Account>().AsNoTracking().Where(e => e.CompanyId == companyId && (includeInactive || e.IsActive));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Title.Contains(term) || e.Code.Contains(term) || e.TaxNumber.Contains(term));
        }

        return ToPageAsync(query.OrderBy(e => e.Code), page, size, ct);
    }

    public Task<Page<Product>> ListProductsAsync(
        Guid companyId, string? search, bool includeInactive, int page, int size, CancellationToken ct)
    {
        var query = db.Set<Product>().AsNoTracking().Where(e => e.CompanyId == companyId && (includeInactive || e.IsActive));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Name.Contains(term) || e.Sku.Contains(term));
        }

        return ToPageAsync(query.OrderBy(e => e.Sku), page, size, ct);
    }

    public Task<Page<InvoiceDto>> ListInvoicesAsync(
        Guid companyId, Guid? accountId, InvoiceStatus? status, int page, int size, CancellationToken ct)
    {
        var invoices = db.Set<Invoice>().AsNoTracking().Where(i => i.CompanyId == companyId
            && (accountId == null || i.AccountId == accountId) && (status == null || i.Status == status));
        var query = from invoice in invoices
                    join account in db.Set<Account>() on new { invoice.CompanyId, Id = invoice.AccountId }
                        equals new { account.CompanyId, account.Id }
                    orderby invoice.IssueDate descending, invoice.Id descending
                    select new InvoiceDto(invoice.Id, invoice.AccountId, account.Title, invoice.IssueDate, invoice.DueDate,
                        invoice.Notes, invoice.InvoiceNumber, invoice.Ettn, invoice.Status, invoice.AllowanceTotalAmount,
                        invoice.TaxExclusiveAmount, invoice.TotalVatAmount, invoice.PayableAmount, invoice.PaidAmount,
                        Array.Empty<InvoiceLineDto>(), invoice.Profile, invoice.Kind, invoice.VatTreatmentCode,
                        invoice.WithheldVatAmount, invoice.OriginalInvoiceId, invoice.ReturnFinalized);

        return ToPageAsync(query, page, size, ct);
    }

    public Task<Page<Payment>> ListPaymentsAsync(Guid companyId, Guid? accountId, int page, int size, CancellationToken ct) =>
        ToPageAsync(db.Set<Payment>().AsNoTracking().Where(e => e.CompanyId == companyId && (accountId == null || e.AccountId == accountId))
            .OrderByDescending(e => e.PaymentDate).ThenByDescending(e => e.Id), page, size, ct);

    public Task<Account?> FindAccountAsync(Guid companyId, Guid id, CancellationToken ct) =>
        db.Set<Account>().SingleOrDefaultAsync(e => e.CompanyId == companyId && e.Id == id, ct);

    public Task<Product?> FindProductAsync(Guid companyId, Guid id, CancellationToken ct) =>
        db.Set<Product>().SingleOrDefaultAsync(e => e.CompanyId == companyId && e.Id == id, ct);

    public Task<Dictionary<Guid, Product>> FindProductsAsync(Guid companyId, Guid[] ids, CancellationToken ct) =>
        db.Set<Product>().AsNoTracking().Where(e => e.CompanyId == companyId && ids.Contains(e.Id)).ToDictionaryAsync(e => e.Id, ct);

    public Task<Product?> LockProductAsync(Guid companyId, Guid id, CancellationToken ct) =>
        db.Set<Product>().FromSqlInterpolated($"""
            SELECT * FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE CompanyId = {companyId} AND Id = {id}
            """).SingleOrDefaultAsync(ct);

    public Task<Invoice?> FindInvoiceAsync(Guid companyId, Guid id, CancellationToken ct) =>
        db.Set<Invoice>().Include(e => e.Lines).SingleOrDefaultAsync(e => e.CompanyId == companyId && e.Id == id, ct);

    public Task<Invoice?> LockInvoiceAsync(Guid companyId, Guid id, CancellationToken ct) =>
        db.Set<Invoice>().FromSqlInterpolated($"""
            SELECT * FROM dbo.Invoices WITH (UPDLOCK, HOLDLOCK) WHERE CompanyId = {companyId} AND Id = {id}
            """).SingleOrDefaultAsync(ct);

    public Task<InvoiceSequence?> LockSequenceAsync(Guid companyId, string prefix, int year, CancellationToken ct) =>
        db.Set<InvoiceSequence>().FromSqlInterpolated($"""
            SELECT * FROM dbo.InvoiceSequences WITH (UPDLOCK, HOLDLOCK)
            WHERE CompanyId = {companyId} AND Prefix = {prefix} AND Year = {year}
            """).SingleOrDefaultAsync(ct);

    public Task<Payment?> LockPaymentRequestAsync(Guid companyId, Guid requestId, CancellationToken ct) =>
        db.Set<Payment>().FromSqlInterpolated($"""
            SELECT * FROM dbo.Payments WITH (UPDLOCK, HOLDLOCK) WHERE CompanyId = {companyId} AND RequestId = {requestId}
            """).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<StatementRow>> ReadStatementAsync(
        Guid companyId, Guid accountId, DateOnly startDate, DateOnly endDate, CancellationToken ct) =>
        await db.Database.SqlQuery<StatementRow>($"""
            SELECT Id, TransactionDate, TransactionType, Description, Debit, Credit, RunningBalance
            FROM (
                SELECT Id, TransactionDate, TransactionType, Description, Debit, Credit,
                    CAST(SUM(Debit - Credit) OVER (ORDER BY TransactionDate, Id ROWS UNBOUNDED PRECEDING) AS decimal(28,2)) AS RunningBalance
                FROM (
                    SELECT Id, TransactionDate, TransactionType, Description, Debit, Credit
                    FROM dbo.AccountTransactions
                    WHERE CompanyId = {companyId} AND AccountId = {accountId} AND TransactionDate <= {endDate}
                    UNION ALL
                    SELECT CAST(0 AS bigint), {startDate}, 0, N'', CAST(0 AS decimal(18,2)), CAST(0 AS decimal(18,2))
                ) AS movements
            ) AS ledger
            WHERE TransactionDate >= {startDate}
            ORDER BY TransactionDate, Id
            """).ToListAsync(ct);

    public Task<List<XsltTemplate>> ListXsltTemplatesAsync(Guid companyId, CancellationToken ct) =>
        db.Set<XsltTemplate>().AsNoTracking().Where(item => item.CompanyId == companyId).OrderBy(item => item.Name).ToListAsync(ct);

    public Task<XsltTemplate?> FindXsltTemplateAsync(Guid companyId, Guid id, CancellationToken ct) =>
        db.Set<XsltTemplate>().SingleOrDefaultAsync(item => item.CompanyId == companyId && item.Id == id, ct);

    public void Add<T>(T entity) where T : class => db.Add(entity);
    public void Remove<T>(T entity) where T : class => db.Remove(entity);

    public Task RemoveInvoiceLinesAsync(Guid invoiceId, CancellationToken ct) =>
        db.Set<InvoiceLine>().Where(l => l.InvoiceId == invoiceId).ExecuteDeleteAsync(ct);

    public Task SaveAsync(CancellationToken ct) => unitOfWork.SaveChangesAsync(ct);

    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        T result = default!;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // SQL Server may retry the whole transaction after a transient failure.
            db.ChangeTracker.Clear();
            result = await operation(token);
        }, ct);
        return result;
    }

    private static async Task<Page<T>> ToPageAsync<T>(IQueryable<T> query, int page, int size, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new(items, total, page, size);
    }
}
