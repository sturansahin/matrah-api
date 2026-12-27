using Matrah.Application.Abstractions;
using Matrah.Application.Documents;
using Matrah.Infrastructure.Documents;
using Matrah.Infrastructure.Persistence;
using Matrah.Infrastructure.Repositories;
using Matrah.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Matrah.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection yapılandırılmalıdır.");

        services.AddDbContext<MatrahDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(MatrahDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            }));

        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAccountingStore, AccountingStore>();
        services.AddSingleton<IInvoiceDocumentRenderer, UblInvoiceRenderer>();
        services.AddScoped<IMockGibStore, MockGibStore>();
        services.AddScoped<IMockInboxStore, MockInboxStore>();
        services.AddScoped<ICompanyDashboard, CompanyDashboardStore>();
        services.AddSingleton<IGibIntegratorAdapter, MockGibAdapter>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();

        return services;
    }
}
