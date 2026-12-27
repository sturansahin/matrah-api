using Matrah.Application.Abstractions;
using Matrah.Application.Services;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;

namespace Matrah.Application.Documents;

public sealed record MockGibEventDto(int StatusCode, string Message, DateTime OccurredAtUtc);
public sealed record MockGibEnvelopeDto(Guid Id, Guid InvoiceId, string InvoiceNumber, int StatusCode,
    IReadOnlyList<MockGibEventDto> History);
public sealed record MockGibAdvanceRequest(int ExpectedStatusCode);

public sealed record MockGibJob(Guid CompanyId, Guid EnvelopeId, int StatusCode);

public interface IMockGibStore
{
    Task<MockGibEnvelope?> FindByInvoiceAsync(Guid company, Guid invoice, CancellationToken ct);
    Task<Guid?> FindInvoiceIdAsync(Guid company, Guid envelope, CancellationToken ct);
    Task<List<MockGibEnvelope>> RecentAsync(Guid company, CancellationToken ct);
    Task<List<MockGibJob>> DueAsync(DateTime cutoff, CancellationToken ct);
}

public interface IGibIntegratorAdapter
{
    void Queue(MockGibEnvelope envelope);
    bool Advance(MockGibEnvelope envelope);
}

public sealed class MockGibService(IAccountingStore accounting, IMockGibStore envelopes,
    InvoiceDocumentService documents, IGibIntegratorAdapter adapter)
{
    public async Task<IReadOnlyList<MockGibEnvelopeDto>> RecentAsync(Guid company, CancellationToken ct) =>
        (await envelopes.RecentAsync(company, ct)).Select(Map).ToArray();

    public async Task<Result<MockGibEnvelopeDto>> GetAsync(Guid company, Guid invoice, CancellationToken ct) =>
        await envelopes.FindByInvoiceAsync(company, invoice, ct) is { } row
            ? Result<MockGibEnvelopeDto>.Success(Map(row))
            : Result<MockGibEnvelopeDto>.Failure(Missing());

    public Task<Result<MockGibEnvelopeDto>> SendAsync(Guid company, Guid invoiceId, CancellationToken ct) =>
        accounting.InTransactionAsync(async token =>
        {
            var invoice = await accounting.LockInvoiceAsync(company, invoiceId, token);
            if (invoice is null)
                return Result<MockGibEnvelopeDto>.Failure(SalesInvoiceService.InvoiceMissing());
            if (await envelopes.FindByInvoiceAsync(company, invoiceId, token) is { } existing)
                return Result<MockGibEnvelopeDto>.Success(Map(existing));

            var document = await documents.GetAsync(company, invoiceId, token);
            if (document.IsFailure)
                return Result<MockGibEnvelopeDto>.Failure(document.Error!);
            if (document.Value.Validation.Status != "valid")
                return Conflict("MockGib.SchemaRequired", "Mock gönderim için XSD ve demo belge kontrolleri geçmelidir.");

            var envelope = new MockGibEnvelope
            {
                CompanyId = company, InvoiceId = invoiceId, InvoiceNumber = document.Value.InvoiceNumber
            };
            adapter.Queue(envelope);
            accounting.Add(envelope);
            await accounting.SaveAsync(token);
            return Result<MockGibEnvelopeDto>.Success(Map(envelope));
        }, ct);

    public Task<Result<MockGibEnvelopeDto>> AdvanceAsync(Guid company, Guid envelopeId, int expected, CancellationToken ct) =>
        accounting.InTransactionAsync(async token =>
        {
            var invoiceId = await envelopes.FindInvoiceIdAsync(company, envelopeId, token);
            if (invoiceId is null || await accounting.LockInvoiceAsync(company, invoiceId.Value, token) is null ||
                await envelopes.FindByInvoiceAsync(company, invoiceId.Value, token) is not { } envelope)
                return Result<MockGibEnvelopeDto>.Failure(Missing());
            if (envelope.StatusCode != expected)
                return Conflict("MockGib.StateChanged", "Zarf durumu değişti. Zarfı yenileyin.");
            if (!adapter.Advance(envelope))
                return Conflict("MockGib.Completed", "Mock zarf tamamlandı.");

            await accounting.SaveAsync(token);
            return Result<MockGibEnvelopeDto>.Success(Map(envelope));
        }, ct);

    private static DomainError Missing() => DomainError.NotFound("MockGib.EnvelopeNotFound", "Mock GİB zarfı bulunamadı.");
    private static Result<MockGibEnvelopeDto> Conflict(string code, string message) =>
        Result<MockGibEnvelopeDto>.Failure(DomainError.Conflict(code, message));
    private static MockGibEnvelopeDto Map(MockGibEnvelope envelope) => new(envelope.Id, envelope.InvoiceId,
        envelope.InvoiceNumber, envelope.StatusCode, envelope.Events.OrderBy(entry => entry.Id)
            .Select(entry => new MockGibEventDto(entry.StatusCode, entry.Message, entry.OccurredAtUtc)).ToArray());
}
