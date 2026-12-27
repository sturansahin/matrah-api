using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Auth;
using Matrah.Application.Services;
using Matrah.Application.Validation;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;
using Matrah.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Xunit;

namespace Matrah.UnitTests.Application;

public sealed class AuthServiceTests
{
    private const string ValidVkn = "1234567890";

    [Fact]
    public async Task Register_Login_RefreshRotation_And_Logout_Should_Work_EndToEnd()
    {
        var uow = new InMemoryUnitOfWork();
        var jwt = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "Matrah.Test",
            Audience = "Matrah.Test",
            SigningKey = "Test_Signing_Key_Must_Be_At_Least_32_Bytes_Long_2026!",
            AccessTokenMinutes = 30,
            RefreshTokenDays = 7
        }));
        var hasher = new PasswordHasherService();
        var tenant = new FakeTenantService();

        var service = new AuthService(
            uow,
            jwt,
            hasher,
            tenant,
            new RegisterCompanyRequestValidator(),
            new LoginRequestValidator(),
            new RefreshTokenRequestValidator());

        // 1. Register
        var regResult = await service.RegisterCompanyAsync(BuildValidRegisterRequest());
        Assert.True(regResult.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(regResult.Value.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(regResult.Value.RefreshToken));
        Assert.Equal("Admin", regResult.Value.User.Role);

        // 2. Duplicate VKN rejected with Conflict
        var dupResult = await service.RegisterCompanyAsync(BuildValidRegisterRequest(email: "other@matrah.test"));
        Assert.True(dupResult.IsFailure);
        Assert.Equal(ErrorKind.Conflict, dupResult.Error!.Kind);

        // 3. Login with wrong password fails
        var badLogin = await service.LoginAsync(new LoginRequest("admin@matrah.test", "WrongPass123"));
        Assert.True(badLogin.IsFailure);
        Assert.Equal(ErrorKind.Unauthorized, badLogin.Error!.Kind);

        // 4. Login with valid password succeeds
        var login = await service.LoginAsync(new LoginRequest("admin@matrah.test", "StrongPass1"));
        Assert.True(login.IsSuccess);
        var firstRefresh = login.Value.RefreshToken;

        // 5. Refresh rotates token & invalidates previous token
        var refreshed = await service.RefreshTokenAsync(new RefreshTokenRequest(firstRefresh));
        Assert.True(refreshed.IsSuccess);
        Assert.NotEqual(firstRefresh, refreshed.Value.RefreshToken);

        var replayOld = await service.RefreshTokenAsync(new RefreshTokenRequest(firstRefresh));
        Assert.True(replayOld.IsFailure);
        Assert.Equal(ErrorKind.Unauthorized, replayOld.Error!.Kind);

        // 6. Logout revokes active refresh token
        var logout = await service.LogoutAsync(new LogoutRequest(refreshed.Value.RefreshToken));
        Assert.True(logout.IsSuccess);

        var afterLogout = await service.RefreshTokenAsync(new RefreshTokenRequest(refreshed.Value.RefreshToken));
        Assert.True(afterLogout.IsFailure);
    }

    private static RegisterCompanyRequest BuildValidRegisterRequest(string email = "admin@matrah.test") =>
        new(
            TaxNumber: ValidVkn,
            CompanyTitle: "Matrah Teknoloji A.Ş.",
            TaxOffice: "Seyhan",
            Address: "Atatürk Bulvarı No:10",
            District: "Seyhan",
            City: "Adana",
            FirstName: null,
            LastName: null,
            CompanyEmail: "info@matrah.test",
            Phone: "+905551112233",
            AdminFullName: "Turan Şahin",
            AdminEmail: email,
            Password: "StrongPass1");

    private sealed class FakeTenantService : ICurrentTenantService
    {
        public Guid? CompanyId { get; set; }
        public Guid? UserId { get; set; }
        public string? Role { get; set; }
        public bool IsAuthenticated => UserId.HasValue;
    }

    private sealed class InMemoryUnitOfWork : IUnitOfWork
    {
        private readonly List<Company> _companies = [];
        private readonly List<User> _users = [];

        public InMemoryUnitOfWork()
        {
            Companies = new FakeCompanyRepo(_companies);
            Users = new FakeUserRepo(_users);
        }

        public ICompanyRepository Companies { get; }
        public IUserRepository Users { get; }

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken ct = default) => operation(ct);

        private sealed class FakeCompanyRepo(List<Company> store) : ICompanyRepository
        {
            public Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
                Task.FromResult(store.FirstOrDefault(c => c.Id == id));

            public Task<bool> ExistsByTaxNumberAsync(string taxNumber, CancellationToken ct = default) =>
                Task.FromResult(store.Any(c => c.TaxNumber == taxNumber));

            public Task AddAsync(Company company, CancellationToken ct = default)
            {
                store.Add(company);
                return Task.CompletedTask;
            }
        }

        private sealed class FakeUserRepo(List<User> store) : IUserRepository
        {
            public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
                Task.FromResult(store.FirstOrDefault(u => u.Id == id));

            public Task<User?> FindByEmailIgnoreFiltersAsync(string email, CancellationToken ct = default) =>
                Task.FromResult(store.FirstOrDefault(u => u.Email == email));

            public Task<User?> FindByRefreshTokenHashIgnoreFiltersAsync(string refreshTokenHash, CancellationToken ct = default) =>
                Task.FromResult(store.FirstOrDefault(u => u.RefreshTokenHash == refreshTokenHash));

            public Task<bool> ExistsByEmailIgnoreFiltersAsync(string email, CancellationToken ct = default) =>
                Task.FromResult(store.Any(u => u.Email == email));

            public Task AddAsync(User user, CancellationToken ct = default)
            {
                store.Add(user);
                return Task.CompletedTask;
            }
        }
    }
}
