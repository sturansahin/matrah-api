using Matrah.Domain.Common;

namespace Matrah.Domain.Entities;

public enum MockIncomingStatus { Pending, Accepted, Rejected, Cancelled }

public sealed class MockIncomingInvoice : BaseEntity
{
    public Guid CompanyId { get; init; }
    public Guid RequestId { get; init; }
    public Guid Ettn { get; init; }
    public string InvoiceNumber { get; init; } = "";
    public DateOnly IssueDate { get; init; }
    public DateTime ReceivedAtUtc { get; init; }
    public DateTime ReplyByUtc { get; init; }
    public string SupplierTitle { get; init; } = "";
    public string SupplierTaxNumber { get; init; } = "";
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = "";
    public decimal Quantity { get; init; }
    public decimal PayableAmount { get; init; }
    public string InvoiceXml { get; init; } = "";
    public MockIncomingStatus Status { get; set; }
    public Guid? SupplierAccountId { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public DateTime? ReversedAtUtc { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
    public string? ResponseXml { get; set; }
}

public static class MockTaxpayerDirectory
{
    public const string SupplierTaxNumber = "9990040406";
    public const string SupplierTitle = "Matrah Demo Tedarik";

    public static bool IsRegistered(string taxNumber) => taxNumber == SupplierTaxNumber;
    public static string? Alias(string taxNumber) =>
        IsRegistered(taxNumber) ? $"urn:mail:pk@{taxNumber}.matrah.mock" : null;
}
