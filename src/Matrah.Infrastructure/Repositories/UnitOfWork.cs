using Matrah.Application.Abstractions;
using Matrah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Infrastructure.Repositories;

public sealed class UnitOfWork(
    MatrahDbContext dbContext,
    ICompanyRepository companies,
    IUserRepository users) : IUnitOfWork
{
    public ICompanyRepository Companies { get; } = companies;
    public IUserRepository Users { get; } = users;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        dbContext.SaveChangesAsync(ct);

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken ct = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                await operation(ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        });
    }
}
