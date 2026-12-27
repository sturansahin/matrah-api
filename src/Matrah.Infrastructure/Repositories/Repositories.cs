using Matrah.Application.Abstractions;
using Matrah.Domain.Entities;
using Matrah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Infrastructure.Repositories;

public sealed class CompanyRepository(MatrahDbContext dbContext) : ICompanyRepository
{
    public Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Companies.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExistsByTaxNumberAsync(string taxNumber, CancellationToken ct = default) =>
        dbContext.Companies.AnyAsync(c => c.TaxNumber == taxNumber, ct);

    public Task AddAsync(Company company, CancellationToken ct = default) =>
        dbContext.Companies.AddAsync(company, ct).AsTask();
}

public sealed class UserRepository(MatrahDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> FindByEmailIgnoreFiltersAsync(string email, CancellationToken ct = default) =>
        dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> FindByRefreshTokenHashIgnoreFiltersAsync(string refreshTokenHash, CancellationToken ct = default) =>
        dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.RefreshTokenHash == refreshTokenHash, ct);

    public Task<bool> ExistsByEmailIgnoreFiltersAsync(string email, CancellationToken ct = default) =>
        dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email, ct);

    public Task AddAsync(User user, CancellationToken ct = default) =>
        dbContext.Users.AddAsync(user, ct).AsTask();
}
