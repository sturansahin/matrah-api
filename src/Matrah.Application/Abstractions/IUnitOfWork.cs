namespace Matrah.Application.Abstractions;

public interface IUnitOfWork
{
    ICompanyRepository Companies { get; }
    IUserRepository Users { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken ct = default);
}
