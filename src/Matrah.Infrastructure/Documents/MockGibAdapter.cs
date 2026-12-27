using Matrah.Application.Documents;
using Matrah.Domain.Entities;
using Matrah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Infrastructure.Documents;

internal sealed class MockGibAdapter : IGibIntegratorAdapter
{
    public void Queue(MockGibEnvelope envelope) => envelope.Record(1000, "Mock zarf kuyruğa alındı.", DateTime.UtcNow);

    public bool Advance(MockGibEnvelope envelope)
    {
        var (next, message) = envelope.StatusCode switch
        {
            1000 => (1100, "Mock zarf işleniyor."),
            1100 => (1200, "Mock zarf kontrolü tamamlandı."),
            1200 => (1220, "Mock alıcıya iletim bekleniyor."),
            1220 => (1300, "Mock teslim tamamlandı."),
            _ => (0, "")
        };
        if (next == 0)
            return false;
        envelope.Record(next, message, DateTime.UtcNow);
        return true;
    }
}

internal sealed class MockGibStore(MatrahDbContext db) : IMockGibStore
{
    public Task<MockGibEnvelope?> FindByInvoiceAsync(Guid company, Guid invoice, CancellationToken ct) =>
        db.Set<MockGibEnvelope>().Include(row => row.Events)
            .SingleOrDefaultAsync(row => row.CompanyId == company && row.InvoiceId == invoice, ct);

    public Task<Guid?> FindInvoiceIdAsync(Guid company, Guid envelope, CancellationToken ct) =>
        db.Set<MockGibEnvelope>().AsNoTracking().Where(row => row.CompanyId == company && row.Id == envelope)
            .Select(row => (Guid?)row.InvoiceId).SingleOrDefaultAsync(ct);

    public Task<List<MockGibJob>> DueAsync(DateTime cutoff, CancellationToken ct) =>
        db.Set<MockGibEnvelope>().AsNoTracking()
            .Where(row => row.StatusCode < 1300 && (row.UpdatedAtUtc ?? row.CreatedAtUtc) <= cutoff)
            .OrderBy(row => row.UpdatedAtUtc ?? row.CreatedAtUtc)
            .ThenBy(row => row.Id)
            .Select(row => new MockGibJob(row.CompanyId, row.Id, row.StatusCode)).Take(50).ToListAsync(ct);

    public Task<List<MockGibEnvelope>> RecentAsync(Guid company, CancellationToken ct) =>
        db.Set<MockGibEnvelope>().AsNoTracking().Where(row => row.CompanyId == company).Include(row => row.Events)
            .OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id).Take(50).ToListAsync(ct);
}
