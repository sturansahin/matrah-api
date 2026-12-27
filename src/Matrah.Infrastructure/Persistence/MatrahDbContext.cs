using Matrah.Application.Abstractions;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Infrastructure.Persistence;

public sealed class MatrahDbContext(
    DbContextOptions<MatrahDbContext> options,
    ICurrentTenantService currentTenant) : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.UseCollation("Turkish_CI_AS");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MatrahDbContext).Assembly);
        AccountingModel.Configure(modelBuilder);

        // Multi-tenant güvenlik kalkanı: Kimlik doğrulamalı isteklerde yalnızca aktif şirketin kullanıcıları görülür.
        modelBuilder.Entity<User>()
            .HasQueryFilter(u => !currentTenant.CompanyId.HasValue || u.CompanyId == currentTenant.CompanyId.Value);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAtUtc = utcNow;
            else if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAtUtc = utcNow;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
