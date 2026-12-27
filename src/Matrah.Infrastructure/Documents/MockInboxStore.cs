using Matrah.Application.Documents;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Entities;
using Matrah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Infrastructure.Documents;

internal sealed class MockInboxStore(MatrahDbContext db) : IMockInboxStore
{
    public async Task<Page<MockIncomingInvoice>> ListAsync(Guid company, int page, int size, CancellationToken ct)
    {
        var query = db.Set<MockIncomingInvoice>().AsNoTracking().Where(row => row.CompanyId == company);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(row => row.ReceivedAtUtc).ThenByDescending(row => row.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new(rows, total, page, size);
    }

    public Task<MockIncomingInvoice?> FindAsync(Guid company, Guid id, bool forUpdate, CancellationToken ct) =>
        forUpdate ? db.Set<MockIncomingInvoice>().FromSqlInterpolated($"""
            SELECT * FROM dbo.MockIncomingInvoices WITH (UPDLOCK, HOLDLOCK) WHERE CompanyId = {company} AND Id = {id}
            """).SingleOrDefaultAsync(ct) :
        db.Set<MockIncomingInvoice>().AsNoTracking().SingleOrDefaultAsync(row => row.CompanyId == company && row.Id == id, ct);

    public Task<MockIncomingInvoice?> FindRequestAsync(Guid company, Guid request, CancellationToken ct) =>
        db.Set<MockIncomingInvoice>().FromSqlInterpolated($"""
            SELECT * FROM dbo.MockIncomingInvoices WITH (UPDLOCK, HOLDLOCK) WHERE CompanyId = {company} AND RequestId = {request}
            """).SingleOrDefaultAsync(ct);

    public Task<List<MockInboxExpiry>> ExpiredAsync(DateTime now, CancellationToken ct) =>
        db.Set<MockIncomingInvoice>().AsNoTracking()
            .Where(row => row.Status == MockIncomingStatus.Pending && row.ReplyByUtc <= now)
            .OrderBy(row => row.ReplyByUtc).ThenBy(row => row.Id)
            .Select(row => new MockInboxExpiry(row.CompanyId, row.Id)).Take(50).ToListAsync(ct);

    public Task<Account?> LockSupplierAsync(Guid company, string taxNumber, CancellationToken ct) =>
        db.Set<Account>().FromSqlInterpolated($"""
            SELECT * FROM dbo.Accounts WITH (UPDLOCK, HOLDLOCK)
            WHERE CompanyId = {company} AND TaxNumber = CAST({taxNumber} AS varchar(11))
            """).SingleOrDefaultAsync(ct);
}
