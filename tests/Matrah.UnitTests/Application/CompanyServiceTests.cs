using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Company;
using Matrah.Application.Services;
using Matrah.Application.Validation;
using Matrah.Domain.Entities;
using Matrah.Domain.ValueObjects;
using Xunit;

namespace Matrah.UnitTests.Application;

public sealed class CompanyServiceTests
{
    [Fact]
    public async Task UpdateProfile_Should_Normalize_Iban_And_Persist_Changes()
    {
        var company = Company.Create(
            TaxNumber.Create("1234567890").Value,
            "Matrah A.Ş.",
            "Seyhan",
            "Eski Adres",
            "Seyhan",
            "Adana").Value;

        var uow = new SingleCompanyUnitOfWork(company);
        var tenant = new StaticTenantService(company.Id);
        var service = new CompanyService(uow, tenant, new UpdateCompanyProfileRequestValidator());

        var update = await service.UpdateProfileAsync(new UpdateCompanyProfileRequest(
            Title: "Matrah Yazılım A.Ş.",
            TaxOffice: "Çukurova",
            Address: "Yeni Adres No:42",
            District: "Çukurova",
            City: "Adana",
            FirstName: null,
            LastName: null,
            MersisNo: "0123456789012345",
            TradeRegistryNo: "98765",
            Email: "FINANS@MATRAH.TEST",
            Phone: "+905551112233",
            Website: "https://matrah.local",
            Iban: "tr33 0006 1005 1978 6457 8413 26",
            GibAlias: "urn:mail:defaultpk@matrah.local"));

        Assert.True(update.IsSuccess);
        Assert.Equal("Matrah Yazılım A.Ş.", update.Value.Title);
        Assert.Equal("TR330006100519786457841326", update.Value.Iban);
        Assert.Equal("finans@matrah.test", update.Value.Email);
        Assert.True(uow.Saved);
    }

    private sealed class StaticTenantService(Guid companyId) : ICurrentTenantService
    {
        public Guid? CompanyId => companyId;
        public Guid? UserId => Guid.NewGuid();
        public string? Role => "Admin";
        public bool IsAuthenticated => true;
    }

    private sealed class SingleCompanyUnitOfWork(Company company) : IUnitOfWork
    {
        public bool Saved { get; private set; }
        public ICompanyRepository Companies { get; } = new Repo(company);
        public IUserRepository Users => throw new NotImplementedException();

        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            Saved = true;
            return Task.FromResult(1);
        }

        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken ct = default) =>
            operation(ct);

        private sealed class Repo(Company c) : ICompanyRepository
        {
            public Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
                Task.FromResult<Company?>(id == c.Id ? c : null);
            public Task<bool> ExistsByTaxNumberAsync(string taxNumber, CancellationToken ct = default) =>
                Task.FromResult(c.TaxNumber == taxNumber);
            public Task AddAsync(Company entity, CancellationToken ct = default) => Task.CompletedTask;
        }
    }
}
