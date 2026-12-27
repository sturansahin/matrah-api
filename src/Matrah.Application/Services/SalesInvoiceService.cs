using System.Globalization;
using System.Text.Json;
using Matrah.Application.Abstractions;
using Matrah.Application.Documents;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Accounting;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;

namespace Matrah.Application.Services;

public sealed class SalesInvoiceService(IAccountingStore store, IUnitOfWork unitOfWork)
{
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
            var isReturn = request.Kind == InvoiceKind.Return;
            if (request.IssueDate == default || request.DueDate < request.IssueDate || !Enum.IsDefined(request.Profile) ||
                !Enum.IsDefined(request.Kind) || (isReturn != request.OriginalInvoiceId.HasValue))
                return Invalid("Invoice.InvalidDraft", "Fatura tarihi, senaryo, tür veya kaynak fatura geçersiz.");

            var account = await store.FindAccountAsync(company, request.AccountId, token);
            if (account is null)
                return Result<InvoiceDto>.Failure(AccountingCatalogService.AccountMissing());
            if (!isReturn && !CanSellTo(account))
                return Invalid("Invoice.InactiveCustomer", "Fatura için aktif bir müşteri seçin.");

            var invoice = id is { } invoiceId
                ? await store.LockInvoiceAsync(company, invoiceId, token)
                : new Invoice { CompanyId = company };
            if (invoice is null)
                return Result<InvoiceDto>.Failure(InvoiceMissing());
            if (invoice.Status != InvoiceStatus.Draft)
                return Conflict("Invoice.AlreadyFinalized", "Kesinleşmiş fatura değiştirilemez.");

            Invoice? original = null;
            VatTreatment? treatment = null;
            InvoiceLine[] lines;
            if (request.OriginalInvoiceId is { } originalId)
            {
                original = await store.FindInvoiceAsync(company, originalId, token);
                if (!CanReturn(original, account.Id, request.IssueDate))
                    return Invalid("Invoice.InvalidReturn", "Aynı cariye ait kesinleşmiş ve iade edilmemiş bir satış faturası seçin.");

                lines = original!.Lines.Select(line => new InvoiceLine
                {
                    InvoiceId = invoice.Id, LineNumber = line.LineNumber, ProductId = line.ProductId,
                    ItemName = line.ItemName, UnitCode = line.UnitCode, Quantity = line.Quantity, UnitPrice = line.UnitPrice,
                    DiscountRate = line.DiscountRate, DiscountAmount = line.DiscountAmount, LineExtensionAmount = line.LineExtensionAmount,
                    VatRate = line.VatRate, VatAmount = line.VatAmount
                }).ToArray();
            }
            else
            {
                if (request.Lines.Length == 0 || request.Lines.Any(line => line is null || line.ProductId == Guid.Empty ||
                    decimal.Round(line.Quantity, 4) != line.Quantity || decimal.Round(line.UnitPrice, 4) != line.UnitPrice ||
                    decimal.Round(line.DiscountRate, 2) != line.DiscountRate || !AccountingCatalog.VatRates.Contains(line.VatRate)))
                    return Invalid("Invoice.InvalidLines", "En az bir geçerli fatura satırı girin.");

                var list = request.Kind == InvoiceKind.Withholding ? InvoiceVariants.Withholding : InvoiceVariants.Exemptions;
                if (request.Kind is InvoiceKind.Withholding or InvoiceKind.Exemption)
                {
                    treatment = list.SingleOrDefault(option => option.Code == request.VatTreatmentCode);
                    if (treatment is null)
                        return Invalid("Invoice.VatCodeRequired", "Fatura türü için geçerli bir vergi kodu seçin.");

                    if (request.Kind == InvoiceKind.Exemption && request.Lines.Any(line => line.VatRate != 0m))
                        return Invalid("Invoice.ExemptVat", "İstisna faturasında KDV oranı sıfır olmalıdır.");
                }

                var products = await store.FindProductsAsync(company, request.Lines.Select(line => line.ProductId).Distinct().ToArray(), token);
                if (request.Lines.Any(line => !products.TryGetValue(line.ProductId, out var product) || !product.IsActive))
                    return Invalid("Invoice.UnknownProduct", "Her satırda şirkete ait aktif bir ürün veya hizmet seçin.");

                var amounts = InvoiceCalculator.Calculate(request.Lines
                    .Select(line => new LinePrice(line.Quantity, line.UnitPrice, line.DiscountRate, line.VatRate)).ToArray());
                lines = request.Lines.Select((line, index) => new InvoiceLine
                {
                    InvoiceId = invoice.Id, LineNumber = index + 1, ProductId = line.ProductId,
                    ItemName = products[line.ProductId].Name, UnitCode = products[line.ProductId].UnitCode,
                    Quantity = line.Quantity, UnitPrice = line.UnitPrice, DiscountRate = line.DiscountRate, VatRate = line.VatRate,
                    DiscountAmount = amounts[index].Discount, LineExtensionAmount = amounts[index].Net, VatAmount = amounts[index].Vat
                }).ToArray();
            }

            var net = lines.Sum(line => line.LineExtensionAmount);
            var vat = lines.Sum(line => line.VatAmount);
            if (net + vat <= 0m)
                return Invalid("Invoice.ZeroTotal", "Fatura toplamı sıfırdan büyük olmalıdır.");
            if (request.Kind == InvoiceKind.Withholding &&
                (vat <= 0m || InvoiceVariants.WithholdingLimit(request.IssueDate.Year) is not { } limit || net + vat <= limit))
                return Invalid("Invoice.WithholdingLimit", "Tevkifat için pozitif KDV ve desteklenen yılın KDV dahil sınırını aşan tutar gerekir.");

            if (id is null)
                store.Add(invoice);
            else
                await store.RemoveInvoiceLinesAsync(invoice.Id, token);

            invoice.AccountId = account.Id;
            invoice.IssueDate = request.IssueDate;
            invoice.DueDate = request.DueDate;
            invoice.Notes = AccountingCatalogService.Clean(request.Notes);
            invoice.Profile = original?.Profile ?? request.Profile;
            invoice.Kind = request.Kind;
            invoice.VatTreatmentCode = treatment?.Code;
            invoice.WithholdingPercent = treatment?.Percent ?? 0m;
            invoice.WithheldVatAmount = InvoiceCalculator.RoundMoney(vat * invoice.WithholdingPercent / 100m);
            invoice.OriginalInvoiceId = original?.Id;
            invoice.OriginalInvoiceNumber = original?.InvoiceNumber;
            invoice.OriginalInvoiceIssueDate = original?.IssueDate;
            invoice.AllowanceTotalAmount = lines.Sum(line => line.DiscountAmount);
            invoice.TaxExclusiveAmount = net;
            invoice.TotalVatAmount = vat;
            invoice.PayableAmount = net + vat - invoice.WithheldVatAmount;
            foreach (var line in lines)
                invoice.Lines.Add(line);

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
            if (await store.LockInvoiceAsync(company, id, token) is null)
                return Result<InvoiceDto>.Failure(InvoiceMissing());

            var invoice = (await store.FindInvoiceAsync(company, id, token))!;
            var account = (await store.FindAccountAsync(company, invoice.AccountId, token))!;
            if (invoice.Status == InvoiceStatus.Finalized)
                return Result<InvoiceDto>.Success(Map(invoice, account.Title));
            if (invoice.Kind != InvoiceKind.Return && !CanSellTo(account))
                return Conflict("Invoice.InactiveCustomer", "Cari hesap satış için aktif değil.");

            Invoice? original = null;
            if (invoice.OriginalInvoiceId is { } originalId)
            {
                original = await store.LockInvoiceAsync(company, originalId, token);
                if (!CanReturn(original, account.Id, invoice.IssueDate))
                    return Conflict("Invoice.InvalidReturn", "Kaynak fatura iade için uygun değil.");
            }

            var issuer = await unitOfWork.Companies.GetByIdAsync(company, token);
            if (issuer is null)
                return Conflict("Invoice.MissingIssuer", "Faturayı düzenleyen şirket bulunamadı.");

            var stock = new List<(Product Product, decimal QuantityChange)>();
            // Every finalization locks products in the same order.
            foreach (var group in invoice.Lines.GroupBy(line => line.ProductId).OrderBy(group => group.Key))
            {
                var product = await store.LockProductAsync(company, group.Key, token);
                if (product is null || (original is null && !product.IsActive))
                    return Conflict("Invoice.InactiveProduct", "Faturada pasif bir ürün veya hizmet var.");
                if (product.ProductType == ProductType.Service)
                    continue;

                var quantityChange = group.Sum(line => line.Quantity) * (original is null ? -1m : 1m);
                if (product.StockQuantity + quantityChange < 0m)
                    return Conflict("Invoice.InsufficientStock", $"{product.Name} için yeterli stok yok.");
                stock.Add((product, quantityChange));
            }

            var prefix = invoice.Profile == InvoiceProfile.EArchive ? "EAR" : "MTR";
            var year = invoice.IssueDate.Year;
            var sequence = await store.LockSequenceAsync(company, prefix, year, token);
            if (sequence is null)
            {
                sequence = new InvoiceSequence { CompanyId = company, Prefix = prefix, Year = year };
                store.Add(sequence);
            }
            if (sequence.LastNumber >= 999_999_999)
                return Conflict("Invoice.SequenceExhausted", "Bu yıl için fatura sıra numaraları tükendi.");

            sequence.LastNumber++;
            invoice.InvoiceNumber = string.Create(CultureInfo.InvariantCulture, $"{prefix}{year:D4}{sequence.LastNumber:D9}");
            invoice.Ettn = Guid.NewGuid();
            invoice.Status = InvoiceStatus.Finalized;
            invoice.FinalizedAtUtc = DateTime.UtcNow;
            invoice.DocumentPartiesJson = original?.DocumentPartiesJson ?? JsonSerializer.Serialize(InvoiceParties.Capture(issuer, account));
            if (original is not null)
                original.ReturnFinalized = true;

            store.Add(new AccountTransaction
            {
                CompanyId = company, AccountId = account.Id, InvoiceId = id, TransactionDate = invoice.IssueDate,
                TransactionType = original is null ? TransactionType.Sale : TransactionType.SaleReturn,
                Debit = original is null ? invoice.PayableAmount : 0m,
                Credit = original is not null ? invoice.PayableAmount : 0m,
                Description = $"{(original is null ? "Satış" : "İade")} faturası {invoice.InvoiceNumber}"
            });

            foreach (var (product, quantityChange) in stock)
            {
                product.StockQuantity += quantityChange;
                store.Add(new StockMovement
                {
                    CompanyId = company, ProductId = product.Id, InvoiceId = id,
                    MovementDate = invoice.IssueDate, QuantityChange = quantityChange
                });
            }

            await store.SaveAsync(token);
            return Result<InvoiceDto>.Success(Map(invoice, account.Title));
        }, ct);

    private static bool CanSellTo(Account account) => account.IsActive && account.AccountType != AccountType.Supplier;
    private static bool CanReturn(Invoice? invoice, Guid accountId, DateOnly date) =>
        invoice is { Kind: InvoiceKind.Sale, Status: InvoiceStatus.Finalized, ReturnFinalized: false, InvoiceNumber: not null }
        && invoice.AccountId == accountId && date >= invoice.IssueDate;

    internal static DomainError InvoiceMissing() => DomainError.NotFound("Invoice.NotFound", "Fatura bulunamadı.");
    private static Result<InvoiceDto> Conflict(string code, string message) =>
        Result<InvoiceDto>.Failure(DomainError.Conflict(code, message));
    private static Result<InvoiceDto> Invalid(string code, string message) =>
        Result<InvoiceDto>.Failure(DomainError.Validation(code, message));

    private static InvoiceDto Map(Invoice invoice, string title) => new(
        invoice.Id, invoice.AccountId, title, invoice.IssueDate, invoice.DueDate, invoice.Notes,
        invoice.InvoiceNumber, invoice.Ettn, invoice.Status, invoice.AllowanceTotalAmount, invoice.TaxExclusiveAmount,
        invoice.TotalVatAmount, invoice.PayableAmount, invoice.PaidAmount,
        invoice.Lines.OrderBy(line => line.LineNumber).Select(line => new InvoiceLineDto(
            line.LineNumber, line.ProductId, line.ItemName, line.UnitCode, line.Quantity, line.UnitPrice,
            line.DiscountRate, line.DiscountAmount, line.LineExtensionAmount, line.VatRate, line.VatAmount)).ToArray(),
        invoice.Profile, invoice.Kind, invoice.VatTreatmentCode, invoice.WithheldVatAmount, invoice.OriginalInvoiceId, invoice.ReturnFinalized);
}
