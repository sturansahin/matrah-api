using FluentValidation;
using Matrah.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Matrah.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICompanyService, CompanyService>();
        return services;
    }
}
