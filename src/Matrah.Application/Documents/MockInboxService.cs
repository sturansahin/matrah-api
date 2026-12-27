using System.ComponentModel.DataAnnotations;
using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Application.Services;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;

namespace Matrah.Application.Documents;

public sealed record MockInboxReceive(Guid RequestId, Guid ProductId);
public sealed record MockInboxReply([Required] bool? Accept, [StringLength(500)] string? Reason);
public sealed record MockInboxRow(Guid Id, Guid Ettn, string InvoiceNumber, string SupplierTitle, string ProductName, decimal Quantity,
    decimal PayableAmount, DateTime ReceivedAtUtc, DateTime ReplyByUtc, MockIncomingStatus Status, bool Posted, bool Reversed, bool HasReply);
public sealed record MockInboxDetail(MockInboxRow Invoice, string Xml, string Html, InvoiceSchemaReport Validation, string? ResponseXml);

public sealed record MockInboxExpiry(Guid CompanyId, Guid Id);

public interface IMockInboxStore
{
    Task<Page<MockIncomingInvoice>> ListAsync(Guid company, int page, int size, CancellationToken ct);
    Task<MockIncomingInvoice?> FindAsync(Guid company, Guid id, bool forUpdate, CancellationToken ct);
    Task<MockIncomingInvoice?> FindRequestAsync(Guid company, Guid request, CancellationToken ct);
    Task<Account?> LockSupplierAsync(Guid company, string taxNumber, CancellationToken ct);
    Task<List<MockInboxExpiry>> ExpiredAsync(DateTime now, CancellationToken ct);
}

public sealed class MockInboxService(IAccountingStore accounting, IUnitOfWork unitOfWork, IMockInboxStore inbox,
    IInvoiceDocumentRenderer renderer)
{
    public async Task<Page<MockInboxRow>> ListAsync(Guid company, int page, int size, CancellationToken ct)
    {
        var rows = await inbox.ListAsync(company, page, size, ct);
        return new(rows.Items.Select(Map).ToArray(), rows.Total, rows.PageNumber, rows.PageSize);
    }

    public async Task<Result<MockInboxDetail>> GetAsync(Guid company, Guid id, CancellationToken ct)
    {
        var row = await inbox.FindAsync(company, id, false, ct);
        return row is null ? Result<MockInboxDetail>.Failure(Missing()) :
            Result<MockInboxDetail>.Success(new(Map(row), row.InvoiceXml, renderer.Render(row.InvoiceXml),
                renderer.Validate(row.InvoiceXml), row.ResponseXml));
    }

    public Task<Result<MockInboxRow>> ReceiveAsync(Guid company, MockInboxReceive request, CancellationToken ct) =>
        accounting.InTransactionAsync(async token =>
        {
            if (request.RequestId == Guid.Empty || request.ProductId == Guid.Empty)
                return Conflict("MockInbox.Required", "Ürün ve işlem kimliği gerekli.");
            if (await inbox.FindRequestAsync(company, request.RequestId, token) is { } existing)
                return existing.ProductId == request.ProductId ? Result<MockInboxRow>.Success(Map(existing)) :
                    Conflict("MockInbox.RequestConflict", "Aynı işlem kimliği farklı bir üründe kullanıldı.");

            var product = await accounting.FindProductAsync(company, request.ProductId, token);
            var customer = await unitOfWork.Companies.GetByIdAsync(company, token);
            if (product is not { IsActive: true } || customer is null)
                return Conflict("MockInbox.ProductRequired", "Şirkete ait aktif bir ürün seçin.");

            const string prefix = "GMD";
            var now = DateTime.UtcNow;
            var sequence = await accounting.LockSequenceAsync(company, prefix, now.Year, token);
            if (sequence is null)
            {
                sequence = new InvoiceSequence { CompanyId = company, Prefix = prefix, Year = now.Year };
                accounting.Add(sequence);
            }
            if (sequence.LastNumber >= 999_999_999L)
                return Conflict("MockInbox.SequenceExhausted", "Mock gelen fatura numaraları tükendi.");

            var number = FormattableString.Invariant($"{prefix}{now.Year:D4}{sequence.LastNumber + 1:D9}");
            var row = MockInboxDocument.Create(request.RequestId, customer, product, number, now, renderer.StylesheetBase64);
            var report = renderer.Validate(row.InvoiceXml);
            if (report.Status != "valid")
                return Conflict("MockInbox.InvalidXml", report.Message);
            sequence.LastNumber++;
            accounting.Add(row);
            await accounting.SaveAsync(token);
            return Result<MockInboxRow>.Success(Map(row));
        }, ct);

    public Task<Result<MockInboxRow>> PostAsync(Guid company, Guid id, CancellationToken ct) =>
        ChangeAsync(company, id, async (row, now, token) =>
        {
            if (row.Status is MockIncomingStatus.Rejected or MockIncomingStatus.Cancelled)
                return DomainError.Conflict("MockInbox.NotPostable", "Red veya iptal edilen fatura muhasebeleştirilemez.");
            return await PostAsync(row, now, token);
        }, ct);

    public Task<Result<MockInboxRow>> RespondAsync(Guid company, Guid id, MockInboxReply reply, CancellationToken ct) =>
        ChangeAsync(company, id, async (row, now, token) =>
        {
            if (reply.Accept is not bool accept)
                return DomainError.Validation("MockInbox.ReplyRequired", "Kabul veya red seçimi gereklidir.");
            var status = accept ? MockIncomingStatus.Accepted : MockIncomingStatus.Rejected;
            if (row.Status == status)
                return null;
            if (row.Status != MockIncomingStatus.Pending || now >= row.ReplyByUtc)
                return DomainError.Conflict("MockInbox.ReplyClosed", "Bu faturanın mock yanıt süresi veya durumu kapalı.");

            const string prefix = "YAN";
            var sequence = await accounting.LockSequenceAsync(company, prefix, now.Year, token);
            if (sequence is null)
            {
                sequence = new InvoiceSequence { CompanyId = company, Prefix = prefix, Year = now.Year };
                accounting.Add(sequence);
            }
            if (sequence.LastNumber >= 999_999_999L)
                return DomainError.Conflict("MockInbox.ReplySequence", "Mock yanıt numaraları tükendi.");

            var number = FormattableString.Invariant($"{prefix}{now.Year:D4}{sequence.LastNumber + 1:D9}");
            var answer = MockInboxDocument.Reply(row, number, accept, AccountingCatalogService.Clean(reply.Reason), now);
            var report = renderer.ValidateResponse(answer);
            if (report.Status != "valid")
                return DomainError.Conflict("MockInbox.InvalidResponse", report.Message);

            var error = accept ? await PostAsync(row, now, token) : await ReverseAsync(row, now, token);
            if (error is not null)
                return error;

            row.Status = status;
            sequence.LastNumber++;
            row.ResponseXml = answer;
            row.RespondedAtUtc = now;
            return null;
        }, ct);

    public Task<Result<MockInboxRow>> AcceptExpiredAsync(Guid company, Guid id, CancellationToken ct) =>
        ChangeAsync(company, id, async (row, now, token) =>
        {
            if (row.Status != MockIncomingStatus.Pending || now < row.ReplyByUtc)
                return null;
            var error = await PostAsync(row, now, token);
            if (error is null)
            {
                row.Status = MockIncomingStatus.Accepted;
                row.RespondedAtUtc = now;
            }
            return error;
        }, ct);

    public Task<Result<MockInboxRow>> CancelAsync(Guid company, Guid id, CancellationToken ct) =>
        ChangeAsync(company, id, async (row, now, token) =>
        {
            if (row.Status == MockIncomingStatus.Cancelled)
                return null;
            if (row.Status != MockIncomingStatus.Accepted)
                return DomainError.Conflict("MockInbox.CancelRequiresAccept", "Mock iptal için fatura kabul edilmiş olmalıdır.");
            var error = await ReverseAsync(row, now, token);
            if (error is null)
                row.Status = MockIncomingStatus.Cancelled;
            return error;
        }, ct);

    private Task<Result<MockInboxRow>> ChangeAsync(Guid company, Guid id,
        Func<MockIncomingInvoice, DateTime, CancellationToken, Task<DomainError?>> operation, CancellationToken ct) =>
        accounting.InTransactionAsync(async token =>
        {
            var row = await inbox.FindAsync(company, id, true, token);
            if (row is null)
                return Result<MockInboxRow>.Failure(Missing());
            var error = await operation(row, DateTime.UtcNow, token);
            if (error is not null)
                return Result<MockInboxRow>.Failure(error);
            await accounting.SaveAsync(token);
            return Result<MockInboxRow>.Success(Map(row));
        }, ct);

    private async Task<DomainError?> PostAsync(MockIncomingInvoice row, DateTime now, CancellationToken ct)
    {
        if (row.PostedAtUtc.HasValue)
            return null;
        var product = await accounting.LockProductAsync(row.CompanyId, row.ProductId, ct);
        if (product is null)
            return DomainError.Conflict("MockInbox.ProductMissing", "Gelen faturanın ürünü bulunamadı.");

        var supplier = await inbox.LockSupplierAsync(row.CompanyId, row.SupplierTaxNumber, ct);
        if (supplier is null)
        {
            supplier = new Account
            {
                CompanyId = row.CompanyId, Code = "320.MOCK." + row.SupplierTaxNumber, Title = row.SupplierTitle,
                TaxNumber = row.SupplierTaxNumber, TaxIdType = TaxIdType.Vkn, AccountType = AccountType.Supplier,
                Address = "Demo tedarik adresi", District = "Çankaya", City = "Ankara", Country = "Türkiye"
            };
            accounting.Add(supplier);
        }
        else if (supplier.AccountType == AccountType.Customer)
        {
            return DomainError.Conflict("MockInbox.SupplierRequired", "Demo tedarikçi vergi numarası için tedarikçi veya karma cari kullanın.");
        }

        row.SupplierAccountId = supplier.Id;
        row.PostedAtUtc = now;
        AddMovements(row, product, supplier.Id, reversing: false, row.IssueDate);
        return null;
    }

    private async Task<DomainError?> ReverseAsync(MockIncomingInvoice row, DateTime now, CancellationToken ct)
    {
        if (row.SupplierAccountId is not { } supplier || row.ReversedAtUtc.HasValue)
            return null;
        var product = await accounting.LockProductAsync(row.CompanyId, row.ProductId, ct);
        if (product is null || (product.ProductType == ProductType.Stock && product.StockQuantity < row.Quantity))
            return DomainError.Conflict("MockInbox.ReversalStock", "Ters kayıt için kullanılabilir stok yetersiz.");

        row.ReversedAtUtc = now;
        AddMovements(row, product, supplier, reversing: true, DateOnly.FromDateTime(now));
        return null;
    }

    private void AddMovements(MockIncomingInvoice row, Product product, Guid supplier, bool reversing, DateOnly date)
    {
        accounting.Add(new AccountTransaction
        {
            CompanyId = row.CompanyId, AccountId = supplier, MockIncomingInvoiceId = row.Id, TransactionDate = date,
            TransactionType = reversing ? TransactionType.PurchaseReversal : TransactionType.Purchase,
            Debit = reversing ? row.PayableAmount : 0m, Credit = reversing ? 0m : row.PayableAmount,
            Description = (reversing ? "Mock alış ters kaydı " : "Mock alış faturası ") + row.InvoiceNumber
        });

        if (product.ProductType != ProductType.Stock)
            return;
        var quantity = reversing ? -row.Quantity : row.Quantity;
        product.StockQuantity += quantity;
        accounting.Add(new StockMovement
        {
            CompanyId = row.CompanyId, ProductId = product.Id, MockIncomingInvoiceId = row.Id,
            MovementDate = date, QuantityChange = quantity
        });
    }

    private static MockInboxRow Map(MockIncomingInvoice row) => new(row.Id, row.Ettn, row.InvoiceNumber,
                row.SupplierTitle, row.ProductName, row.Quantity, row.PayableAmount,
        DateTime.SpecifyKind(row.ReceivedAtUtc, DateTimeKind.Utc), DateTime.SpecifyKind(row.ReplyByUtc, DateTimeKind.Utc),
        row.Status, row.PostedAtUtc.HasValue, row.ReversedAtUtc.HasValue, row.ResponseXml is not null);
    private static DomainError Missing() => DomainError.NotFound("MockInbox.NotFound", "Mock gelen fatura bulunamadı.");
    private static Result<MockInboxRow> Conflict(string code, string message) =>
        Result<MockInboxRow>.Failure(DomainError.Conflict(code, message));
}
