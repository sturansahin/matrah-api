using Matrah.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Matrah.Infrastructure.Persistence;

/// <summary>
/// EF Core CLI (dotnet ef migrations) tasarım zamanında Web Host'u ayağa kaldırmadan
/// güvenle MatrahDbContext üretebilmesi için kullanılır.
/// </summary>
public sealed class MatrahDbContextFactory : IDesignTimeDbContextFactory<MatrahDbContext>
{
    public MatrahDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("MATRAH_DESIGN_CONNECTION_STRING")
            ?? "Server=localhost,1433;Database=MatrahDb;User Id=sa;Password=Matrah_Dev_Strong!2026;TrustServerCertificate=True;Encrypt=True;";

        var optionsBuilder = new DbContextOptionsBuilder<MatrahDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsAssembly(typeof(MatrahDbContext).Assembly.FullName));

        return new MatrahDbContext(optionsBuilder.Options, new DesignTimeTenantService());
    }

    private sealed class DesignTimeTenantService : ICurrentTenantService
    {
        public Guid? CompanyId => null;
        public Guid? UserId => null;
        public string? Role => null;
        public bool IsAuthenticated => false;
    }
}
