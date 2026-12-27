using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Accounting;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;
using Matrah.Domain.ValueObjects;

namespace Matrah.Application.Services;

public sealed class AccountingCatalogService(IAccountingStore store)
{
    public async Task<Page<AccountDto>> ListAccountsAsync(
        Guid company, string? search, bool includeInactive, int page, int size, CancellationToken ct)
    {
        var records = await store.ListAccountsAsync(company, search, includeInactive, page, size, ct);
        return new(records.Items.Select(Map).ToArray(), records.Total, page, size);
    }

    public async Task<Result<AccountDto>> GetAccountAsync(Guid company, Guid id, CancellationToken ct) =>
        await store.FindAccountAsync(company, id, ct) is { } account
            ? Result<AccountDto>.Success(Map(account))
            : Result<AccountDto>.Failure(AccountMissing());

    public async Task<Result<AccountDto>> SaveAccountAsync(Guid company, Guid? id, AccountRequest request, CancellationToken ct)
    {
        var tax = TaxNumber.Create(request.TaxNumber);
        if (tax.IsFailure)
            return Result<AccountDto>.Failure(tax.Error!);

        if (tax.Value.Type == TaxIdType.Tckn &&
            (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName)))
        {
            return Result<AccountDto>.Failure(DomainError.Validation("Account.PersonNameRequired", "TCKN için ad ve soyad zorunludur."));
        }

        var account = id is { } accountId
            ? await store.FindAccountAsync(company, accountId, ct)
            : new Account { CompanyId = company };
        if (account is null)
            return Result<AccountDto>.Failure(AccountMissing());

        account.Code = request.Code.Trim().ToUpperInvariant();
        account.Title = request.Title.Trim();
        account.AccountType = request.AccountType;
        account.TaxNumber = tax.Value.Value;
        account.TaxIdType = tax.Value.Type;
        account.FirstName = Clean(request.FirstName);
        account.LastName = Clean(request.LastName);
        account.TaxOffice = Clean(request.TaxOffice);
        account.Address = request.Address.Trim();
        account.District = request.District.Trim();
        account.City = request.City.Trim();
        account.Country = Clean(request.Country) ?? "Türkiye";
        account.Email = Clean(request.Email);
        account.Phone = Clean(request.Phone);
        if (id is null)
            store.Add(account);

        await store.SaveAsync(ct);
        return Result<AccountDto>.Success(Map(account));
    }

    public async Task<Result> DeactivateAccountAsync(Guid company, Guid id, CancellationToken ct)
    {
        var account = await store.FindAccountAsync(company, id, ct);
        if (account is null)
            return Result.Failure(AccountMissing());

        account.IsActive = false;
        await store.SaveAsync(ct);
        return Result.Success();
    }

    public async Task<Page<ProductDto>> ListProductsAsync(
        Guid company, string? search, bool includeInactive, int page, int size, CancellationToken ct)
    {
        var records = await store.ListProductsAsync(company, search, includeInactive, page, size, ct);
        return new(records.Items.Select(Map).ToArray(), records.Total, page, size);
    }

    public async Task<Result<ProductDto>> GetProductAsync(Guid company, Guid id, CancellationToken ct) =>
        await store.FindProductAsync(company, id, ct) is { } product
            ? Result<ProductDto>.Success(Map(product))
            : Result<ProductDto>.Failure(ProductMissing());

    public async Task<Result<ProductDto>> SaveProductAsync(Guid company, Guid? id, ProductRequest request, CancellationToken ct)
    {
        var unit = request.UnitCode.Trim().ToUpperInvariant();
        var openingStock = request.OpeningStock.GetValueOrDefault();
        if (!AccountingCatalog.Units.Contains(unit) || !AccountingCatalog.VatRates.Contains(request.VatRate) ||
            decimal.Round(request.UnitPrice, 4) != request.UnitPrice || decimal.Round(openingStock, 4) != openingStock ||
            (openingStock != 0m && (id.HasValue || request.ProductType == ProductType.Service)))
        {
            return Result<ProductDto>.Failure(DomainError.Validation(
                "Product.InvalidValues", "Birim, KDV, fiyat veya açılış stoku geçersiz."));
        }

        var product = id is { } productId
            ? await store.FindProductAsync(company, productId, ct)
            : new Product { CompanyId = company, ProductType = request.ProductType, StockQuantity = openingStock };
        if (product is null)
            return Result<ProductDto>.Failure(ProductMissing());
        if (product.ProductType != request.ProductType)
            return Result<ProductDto>.Failure(DomainError.Conflict("Product.TypeImmutable", "Kart türü oluşturulduktan sonra değiştirilemez."));

        product.Sku = request.Sku.Trim().ToUpperInvariant();
        product.Name = request.Name.Trim();
        product.UnitCode = unit;
        product.UnitPrice = request.UnitPrice;
        product.VatRate = request.VatRate;
        if (id is null)
        {
            store.Add(product);
            if (openingStock > 0m)
            {
                store.Add(new StockMovement
                {
                    CompanyId = company,
                    ProductId = product.Id,
                    QuantityChange = openingStock,
                    MovementDate = DateOnly.FromDateTime(DateTime.UtcNow)
                });
            }
        }

        await store.SaveAsync(ct);
        return Result<ProductDto>.Success(Map(product));
    }

    public async Task<Result> DeactivateProductAsync(Guid company, Guid id, CancellationToken ct)
    {
        var product = await store.FindProductAsync(company, id, ct);
        if (product is null)
            return Result.Failure(ProductMissing());

        product.IsActive = false;
        await store.SaveAsync(ct);
        return Result.Success();
    }

    public async Task<Result<StatementDto>> GetStatementAsync(
        Guid company, Guid id, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var start = from ?? DateOnly.MinValue;
        var end = to ?? DateOnly.MaxValue;
        if (start > end)
            return Result<StatementDto>.Failure(DomainError.Validation("Statement.DateRange", "Başlangıç tarihi bitişten sonra olamaz."));
        if (await store.FindAccountAsync(company, id, ct) is null)
            return Result<StatementDto>.Failure(AccountMissing());

        var rows = await store.ReadStatementAsync(company, id, start, end, ct);
        var opening = rows.Single(row => row.Id == 0).RunningBalance;
        var entries = rows.Where(row => row.Id != 0).ToArray();
        var closing = entries.LastOrDefault()?.RunningBalance ?? opening;
        return Result<StatementDto>.Success(new StatementDto(opening, closing, entries));
    }

    internal static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    internal static DomainError AccountMissing() => DomainError.NotFound("Account.NotFound", "Cari hesap bulunamadı.");

    private static DomainError ProductMissing() => DomainError.NotFound("Product.NotFound", "Ürün veya hizmet bulunamadı.");
    private static AccountDto Map(Account a) => new(a.Id, a.Code, a.Title, a.AccountType, a.TaxNumber, a.TaxIdType,
        a.FirstName, a.LastName, a.TaxOffice, a.Address, a.District, a.City, a.Country, a.Email, a.Phone, a.IsActive,
        MockTaxpayerDirectory.IsRegistered(a.TaxNumber), MockTaxpayerDirectory.Alias(a.TaxNumber));
    private static ProductDto Map(Product p) => new(p.Id, p.Sku, p.Name, p.ProductType,
        p.UnitCode, p.UnitPrice, p.VatRate, p.StockQuantity, p.IsActive);
}
