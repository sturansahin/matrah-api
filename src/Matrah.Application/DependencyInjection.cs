using FluentValidation;
using Matrah.Application.Documents;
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
        services.AddScoped<AccountingCatalogService>();
        services.AddScoped<SalesInvoiceService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<InvoiceDocumentService>();
        services.AddScoped<InvoiceStudioService>();
        services.AddScoped<MockGibService>();
        services.AddScoped<MockInboxService>();
        return services;
    }
}
