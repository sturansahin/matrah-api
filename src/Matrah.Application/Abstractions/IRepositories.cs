using Matrah.Domain.Entities;

namespace Matrah.Application.Abstractions;

public interface ICompanyRepository
{
    Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByTaxNumberAsync(string taxNumber, CancellationToken ct = default);
    Task AddAsync(Company company, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> FindByEmailIgnoreFiltersAsync(string email, CancellationToken ct = default);
    Task<User?> FindByRefreshTokenHashIgnoreFiltersAsync(string refreshTokenHash, CancellationToken ct = default);
    Task<bool> ExistsByEmailIgnoreFiltersAsync(string email, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
}
