using Matrah.Domain.Common;

namespace Matrah.Domain.Entities;

public sealed class MockGibEnvelope : BaseEntity
{
    public Guid CompanyId { get; init; }
    public Guid InvoiceId { get; init; }
    public string InvoiceNumber { get; init; } = "";
    public int StatusCode { get; private set; }
    public ICollection<MockGibEvent> Events { get; } = new List<MockGibEvent>();

    public void Record(int code, string message, DateTime occurredAtUtc)
    {
        StatusCode = code;
        Events.Add(new MockGibEvent { EnvelopeId = Id, StatusCode = code, Message = message, OccurredAtUtc = occurredAtUtc });
    }
}

public sealed class MockGibEvent
{
    public long Id { get; private set; }
    public Guid EnvelopeId { get; init; }
    public int StatusCode { get; init; }
    public string Message { get; init; } = "";
    public DateTime OccurredAtUtc { get; init; }
}
