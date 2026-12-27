using System.Globalization;
using System.Text.Json;
using Matrah.Application.Documents;
using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Accounting;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;

namespace Matrah.Application.Services;

public sealed class SalesInvoiceService(IAccountingStore store, IUnitOfWork unitOfWork)
{
    private const string SalesPrefix = "MTR";

    public Task<Page<InvoiceDto>> ListAsync(
        Guid company, Guid? accountId, InvoiceStatus? status, int page, int size, CancellationToken ct) =>
        store.ListInvoicesAsync(company, accountId, status, page, size, ct);

    public async Task<Result<InvoiceDto>> GetAsync(Guid company, Guid id, CancellationToken ct)
    {
        var invoice = await store.FindInvoiceAsync(company, id, ct);
        if (invoice is null)
            return Result<InvoiceDto>.Failure(InvoiceMissing());

        var account = await store.FindAccountAsync(company, invoice.AccountId, ct);
        return Result<InvoiceDto>.Success(Map(invoice, account!.Title));
    }

    public Task<Result<InvoiceDto>> SaveDraftAsync(Guid company, Guid? id, InvoiceRequest request, CancellationToken ct) =>
        store.InTransactionAsync(async token =>
        {
            if (request.IssueDate == default || request.DueDate < request.IssueDate
                || request.Lines.Any(line => line is null || line.ProductId == Guid.Empty
                    || decimal.Round(line.Quantity, 4) != line.Quantity
                    || decimal.Round(line.UnitPrice, 4) != line.UnitPrice
                    || decimal.Round(line.DiscountRate, 2) != line.DiscountRate
                    || !AccountingCatalog.VatRates.Contains(line.VatRate)))
            {
                return Invalid("Invoice.InvalidDraft", "Fatura tarihi, miktar, fiyat, iskonto veya KDV geçersiz.");
            }

            var account = await store.FindAccountAsync(company, request.AccountId, token);
            if (account is null)
                return Result<InvoiceDto>.Failure(AccountingCatalogService.AccountMissing());
            if (!CanSellTo(account))
                return Invalid("Invoice.InactiveCustomer", "Fatura için aktif bir müşteri seçin.");

            var products = await store.FindProductsAsync(company, request.Lines.Select(l => l.ProductId).Distinct().ToArray(), token);
            if (request.Lines.Any(l => !products.TryGetValue(l.ProductId, out var product) || !product.IsActive))
                return Invalid("Invoice.UnknownProduct", "Her satırda şirkete ait aktif bir ürün veya hizmet seçin.");

            var invoice = id is { } invoiceId
                ? await store.LockInvoiceAsync(company, invoiceId, token)
                : new Invoice { CompanyId = company };
            if (invoice is null)
                return Result<InvoiceDto>.Failure(InvoiceMissing());
            if (invoice.Status != InvoiceStatus.Draft)
                return Conflict("Invoice.AlreadyFinalized", "Kesinleşmiş fatura değiştirilemez.");

            var totals = InvoiceCalculator.Calculate(request.Lines
                .Select(l => new LinePrice(l.Quantity, l.UnitPrice, l.DiscountRate, l.VatRate)).ToArray());
            if (totals.Sum(l => l.Net + l.Vat) <= 0m)
                return Invalid("Invoice.ZeroTotal", "Fatura toplamı sıfırdan büyük olmalıdır.");

            if (id is null)
                store.Add(invoice);
            else
                await store.RemoveInvoiceLinesAsync(invoice.Id, token);

            invoice.AccountId = account.Id;
            invoice.IssueDate = request.IssueDate;
            invoice.DueDate = request.DueDate;
            invoice.Notes = AccountingCatalogService.Clean(request.Notes);
            invoice.AllowanceTotalAmount = totals.Sum(l => l.Discount);
            invoice.TaxExclusiveAmount = totals.Sum(l => l.Net);
            invoice.TotalVatAmount = totals.Sum(l => l.Vat);
            invoice.PayableAmount = invoice.TaxExclusiveAmount + invoice.TotalVatAmount;

            for (var index = 0; index < request.Lines.Length; index++)
            {
                var line = request.Lines[index];
                var product = products[line.ProductId];
                invoice.Lines.Add(new InvoiceLine
                {
                    InvoiceId = invoice.Id, LineNumber = index + 1, ProductId = product.Id,
                    ItemName = product.Name, UnitCode = product.UnitCode,
                    Quantity = line.Quantity, UnitPrice = line.UnitPrice, DiscountRate = line.DiscountRate, VatRate = line.VatRate,
                    DiscountAmount = totals[index].Discount, LineExtensionAmount = totals[index].Net, VatAmount = totals[index].Vat
                });
            }

            await store.SaveAsync(token);
            return Result<InvoiceDto>.Success(Map(invoice, account.Title));
        }, ct);

    public Task<Result> DeleteDraftAsync(Guid company, Guid id, CancellationToken ct) =>
        store.InTransactionAsync(async token =>
        {
            var invoice = await store.LockInvoiceAsync(company, id, token);
            if (invoice is null)
                return Result.Failure(InvoiceMissing());
            if (invoice.Status != InvoiceStatus.Draft)
                return Result.Failure(DomainError.Conflict("Invoice.AlreadyFinalized", "Kesinleşmiş fatura silinemez."));

            store.Remove(invoice);
            await store.SaveAsync(token);
            return Result.Success();
        }, ct);

    public Task<Result<InvoiceDto>> FinalizeAsync(Guid company, Guid id, CancellationToken ct) =>
        store.InTransactionAsync(async token =>
        {
            var locked = await store.LockInvoiceAsync(company, id, token);
            if (locked is null)
                return Result<InvoiceDto>.Failure(InvoiceMissing());

            var invoice = (await store.FindInvoiceAsync(company, id, token))!;
            var account = (await store.FindAccountAsync(company, invoice.AccountId, token))!;
            if (invoice.Status == InvoiceStatus.Finalized)
                return Result<InvoiceDto>.Success(Map(invoice, account.Title));
            if (!CanSellTo(account))
                return Conflict("Invoice.InactiveCustomer", "Cari hesap satış için aktif değil.");

            var issuer = await unitOfWork.Companies.GetByIdAsync(company, token);
            if (issuer is null)
                return Conflict("Invoice.MissingIssuer", "Faturayı düzenleyen şirket bulunamadı.");

            var stock = new List<(Product Product, decimal Quantity)>();
            // Every finalization locks products in the same order.
            foreach (var group in invoice.Lines.GroupBy(l => l.ProductId).OrderBy(g => g.Key))
            {
                var product = await store.LockProductAsync(company, group.Key, token);
                if (product is null || !product.IsActive)
                    return Conflict("Invoice.InactiveProduct", "Faturada pasif bir ürün veya hizmet var.");
                if (product.ProductType == ProductType.Service)
                    continue;

                var quantity = group.Sum(l => l.Quantity);
                if (product.StockQuantity < quantity)
                    return Conflict("Invoice.InsufficientStock", $"{product.Name} için yeterli stok yok.");
                stock.Add((product, quantity));
            }

            var year = invoice.IssueDate.Year;
            var sequence = await store.LockSequenceAsync(company, SalesPrefix, year, token);
            if (sequence is null)
            {
                sequence = new InvoiceSequence { CompanyId = company, Prefix = SalesPrefix, Year = year };
                store.Add(sequence);
            }
            if (sequence.LastNumber >= 999_999_999)
                return Conflict("Invoice.SequenceExhausted", "Bu yıl için fatura sıra numaraları tükendi.");

            sequence.LastNumber++;
            invoice.InvoiceNumber = string.Create(CultureInfo.InvariantCulture, $"{SalesPrefix}{year:D4}{sequence.LastNumber:D9}");
            invoice.Ettn = Guid.NewGuid();
            invoice.Status = InvoiceStatus.Finalized;
            invoice.FinalizedAtUtc = DateTime.UtcNow;
            invoice.DocumentPartiesJson = JsonSerializer.Serialize(InvoiceParties.Capture(issuer, account));
            store.Add(new AccountTransaction
            {
                CompanyId = company, AccountId = account.Id, InvoiceId = id, TransactionDate = invoice.IssueDate,
                TransactionType = TransactionType.Sale, Debit = invoice.PayableAmount,
                Description = $"Satış faturası {invoice.InvoiceNumber}"
            });

            foreach (var (product, quantity) in stock)
            {
                product.StockQuantity -= quantity;
                store.Add(new StockMovement
                {
                    CompanyId = company, ProductId = product.Id, InvoiceId = id,
                    MovementDate = invoice.IssueDate, QuantityChange = -quantity
                });
            }

            await store.SaveAsync(token);
            return Result<InvoiceDto>.Success(Map(invoice, account.Title));
        }, ct);

    private static bool CanSellTo(Account account) => account.IsActive && account.AccountType != AccountType.Supplier;
    internal static DomainError InvoiceMissing() => DomainError.NotFound("Invoice.NotFound", "Fatura bulunamadı.");
    private static Result<InvoiceDto> Conflict(string code, string message) =>
        Result<InvoiceDto>.Failure(DomainError.Conflict(code, message));
    private static Result<InvoiceDto> Invalid(string code, string message) =>
        Result<InvoiceDto>.Failure(DomainError.Validation(code, message));

    private static InvoiceDto Map(Invoice invoice, string title) => new(
        invoice.Id, invoice.AccountId, title, invoice.IssueDate, invoice.DueDate, invoice.Notes,
        invoice.InvoiceNumber, invoice.Ettn, invoice.Status, invoice.AllowanceTotalAmount, invoice.TaxExclusiveAmount,
        invoice.TotalVatAmount, invoice.PayableAmount, invoice.PaidAmount,
        invoice.Lines.OrderBy(l => l.LineNumber).Select(l => new InvoiceLineDto(
            l.LineNumber, l.ProductId, l.ItemName, l.UnitCode, l.Quantity, l.UnitPrice,
            l.DiscountRate, l.DiscountAmount, l.LineExtensionAmount, l.VatRate, l.VatAmount)).ToArray());
}
