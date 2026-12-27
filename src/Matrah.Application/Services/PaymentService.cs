using Matrah.Application.Abstractions;
using Matrah.Application.DTOs.Accounting;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;

namespace Matrah.Application.Services;

public sealed class PaymentService(IAccountingStore store)
{
    public async Task<Page<PaymentDto>> ListAsync(Guid company, Guid? account, int page, int size, CancellationToken ct)
    {
        var records = await store.ListPaymentsAsync(company, account, page, size, ct);
        return new(records.Items.Select(Map).ToArray(), records.Total, page, size);
    }

    public Task<Result<PaymentDto>> RecordAsync(Guid company, PaymentRequest request, CancellationToken ct) =>
        store.InTransactionAsync(async token =>
        {
            if (request.RequestId == Guid.Empty || request.PaymentDate == default || decimal.Round(request.Amount, 2) != request.Amount)
                return Result<PaymentDto>.Failure(DomainError.Validation("Payment.Invalid", "İşlem anahtarı, tarih veya tutar geçersiz."));

            var description = AccountingCatalogService.Clean(request.Description);
            var existing = await store.LockPaymentRequestAsync(company, request.RequestId, token);
            if (existing is not null)
            {
                var sameRequest = existing.AccountId == request.AccountId && existing.InvoiceId == request.InvoiceId
                    && existing.PaymentDate == request.PaymentDate && existing.Amount == request.Amount
                    && existing.Direction == request.Direction && existing.Method == request.Method && existing.Description == description;
                return sameRequest ? Result<PaymentDto>.Success(Map(existing))
                    : Conflict("Payment.RequestAlreadyUsed", "Bu işlem anahtarı başka bir tahsilat veya ödeme için kullanıldı.");
            }

            var account = await store.FindAccountAsync(company, request.AccountId, token);
            if (account is null)
                return Result<PaymentDto>.Failure(AccountingCatalogService.AccountMissing());

            if (request.InvoiceId is { } invoiceId)
            {
                var invoice = await store.LockInvoiceAsync(company, invoiceId, token);
                if (invoice is null || invoice.AccountId != account.Id)
                    return Result<PaymentDto>.Failure(SalesInvoiceService.InvoiceMissing());
                if (invoice.Status != InvoiceStatus.Finalized || invoice.Kind == InvoiceKind.Return || invoice.ReturnFinalized
                    || request.Direction != PaymentDirection.Receipt
                    || request.PaymentDate < invoice.IssueDate)
                    return Conflict("Payment.InvoiceNotPayable", "Satış faturası için kesinleşme, tahsilat yönü ve işlem tarihini kontrol edin.");
                if (request.Amount > invoice.PayableAmount - invoice.PaidAmount)
                    return Conflict("Payment.Overpayment", "Tahsilat tutarı kalan fatura bakiyesini aşıyor.");

                invoice.PaidAmount += request.Amount;
            }

            var payment = new Payment
            {
                CompanyId = company, RequestId = request.RequestId, AccountId = account.Id, InvoiceId = request.InvoiceId,
                PaymentDate = request.PaymentDate, Amount = request.Amount, Direction = request.Direction,
                Method = request.Method, Description = description
            };
            var receipt = payment.Direction == PaymentDirection.Receipt;
            store.Add(payment);
            store.Add(new AccountTransaction
            {
                CompanyId = company, AccountId = account.Id, InvoiceId = payment.InvoiceId, PaymentId = payment.Id,
                TransactionDate = payment.PaymentDate, TransactionType = receipt ? TransactionType.Receipt : TransactionType.Disbursement,
                Credit = receipt ? payment.Amount : 0m, Debit = receipt ? 0m : payment.Amount,
                Description = payment.Description ?? (receipt ? "Tahsilat" : "Ödeme")
            });

            await store.SaveAsync(token);
            return Result<PaymentDto>.Success(Map(payment));
        }, ct);

    private static Result<PaymentDto> Conflict(string code, string message) =>
        Result<PaymentDto>.Failure(DomainError.Conflict(code, message));

    private static PaymentDto Map(Payment p) =>
        new(p.Id, p.AccountId, p.InvoiceId, p.PaymentDate, p.Direction, p.Method, p.Amount, p.Description);
}
