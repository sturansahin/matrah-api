using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Entities;

namespace Matrah.Application.Abstractions;

public interface IAccountingStore
{
    Task<Page<Account>> ListAccountsAsync(Guid companyId, string? search, bool includeInactive, int page, int size, CancellationToken ct);
    Task<Page<Product>> ListProductsAsync(Guid companyId, string? search, bool includeInactive, int page, int size, CancellationToken ct);
    Task<Page<InvoiceDto>> ListInvoicesAsync(Guid companyId, Guid? accountId, InvoiceStatus? status, int page, int size, CancellationToken ct);
    Task<Page<Payment>> ListPaymentsAsync(Guid companyId, Guid? accountId, int page, int size, CancellationToken ct);
    Task<Account?> FindAccountAsync(Guid companyId, Guid id, CancellationToken ct);
    Task<Product?> FindProductAsync(Guid companyId, Guid id, CancellationToken ct);
    Task<Dictionary<Guid, Product>> FindProductsAsync(Guid companyId, Guid[] ids, CancellationToken ct);
    Task<Product?> LockProductAsync(Guid companyId, Guid id, CancellationToken ct);
    Task<Invoice?> FindInvoiceAsync(Guid companyId, Guid id, CancellationToken ct);
    Task<Invoice?> LockInvoiceAsync(Guid companyId, Guid id, CancellationToken ct);
    Task<InvoiceSequence?> LockSequenceAsync(Guid companyId, string prefix, int year, CancellationToken ct);
    Task<Payment?> LockPaymentRequestAsync(Guid companyId, Guid requestId, CancellationToken ct);
    Task<IReadOnlyList<StatementRow>> ReadStatementAsync(Guid companyId, Guid accountId, DateOnly startDate, DateOnly endDate, CancellationToken ct);
    Task<List<XsltTemplate>> ListXsltTemplatesAsync(Guid companyId, CancellationToken ct);
    Task<XsltTemplate?> FindXsltTemplateAsync(Guid companyId, Guid id, CancellationToken ct);
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    Task RemoveInvoiceLinesAsync(Guid invoiceId, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct);
}
