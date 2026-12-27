using Matrah.Domain.Common;
using Matrah.Domain.Enums;

namespace Matrah.Domain.Entities;

public enum AccountType { Customer = 1, Supplier = 2, Both = 3 }
public enum ProductType { Stock = 1, Service = 2 }
public enum InvoiceStatus { Draft, Finalized }
public enum InvoiceProfile { Basic, Commercial, EArchive }
public enum InvoiceKind { Sale, Withholding, Exemption, Return }
public enum PaymentDirection { Receipt = 1, Disbursement = 2 }
public enum PaymentMethod { Cash = 1, Transfer = 2, Card = 3 }
public enum TransactionType { Sale = 1, Purchase = 2, Receipt = 3, Disbursement = 4, SaleReturn = 5, PurchaseReversal = 6 }

public sealed class Account : BaseEntity
{
    public Guid CompanyId { get; init; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public AccountType AccountType { get; set; }
    public string TaxNumber { get; set; } = "";
    public TaxIdType TaxIdType { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? TaxOffice { get; set; }
    public string Address { get; set; } = "";
    public string District { get; set; } = "";
    public string City { get; set; } = "";
    public string Country { get; set; } = "Türkiye";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Product : BaseEntity
{
    public Guid CompanyId { get; init; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public ProductType ProductType { get; init; }
    public string UnitCode { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; }
    public decimal StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Invoice : BaseEntity
{
    public Guid CompanyId { get; init; }
    public Guid AccountId { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public string? Notes { get; set; }
    public string? InvoiceNumber { get; set; }
    public Guid? Ettn { get; set; }
    public InvoiceStatus Status { get; set; }
    public decimal AllowanceTotalAmount { get; set; }
    public decimal TaxExclusiveAmount { get; set; }
    public decimal TotalVatAmount { get; set; }
    public decimal PayableAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime? FinalizedAtUtc { get; set; }
    public string? DocumentPartiesJson { get; set; }
    public InvoiceProfile Profile { get; set; }
    public InvoiceKind Kind { get; set; }
    public string? VatTreatmentCode { get; set; }
    public decimal WithholdingPercent { get; set; }
    public decimal WithheldVatAmount { get; set; }
    public Guid? OriginalInvoiceId { get; set; }
    public string? OriginalInvoiceNumber { get; set; }
    public DateOnly? OriginalInvoiceIssueDate { get; set; }
    public bool ReturnFinalized { get; set; }
    public ICollection<InvoiceLine> Lines { get; } = new List<InvoiceLine>();
}

public sealed class InvoiceLine
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InvoiceId { get; init; }
    public int LineNumber { get; init; }
    public Guid ProductId { get; init; }
    public string ItemName { get; init; } = "";
    public string UnitCode { get; init; } = "";
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal DiscountRate { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal LineExtensionAmount { get; init; }
    public decimal VatRate { get; init; }
    public decimal VatAmount { get; init; }
}

public sealed class InvoiceSequence
{
    public Guid CompanyId { get; init; }
    public string Prefix { get; init; } = "";
    public int Year { get; init; }
    public long LastNumber { get; set; }
}

public sealed class AccountTransaction
{
    public long Id { get; private set; }
    public Guid CompanyId { get; init; }
    public Guid AccountId { get; init; }
    public Guid? InvoiceId { get; init; }
    public Guid? PaymentId { get; init; }
    public Guid? MockIncomingInvoiceId { get; init; }
    public DateOnly TransactionDate { get; init; }
    public TransactionType TransactionType { get; init; }
    public decimal Debit { get; init; }
    public decimal Credit { get; init; }
    public string Description { get; init; } = "";
}

public sealed class Payment : BaseEntity
{
    public Guid CompanyId { get; init; }
    public Guid RequestId { get; init; }
    public Guid AccountId { get; init; }
    public Guid? InvoiceId { get; init; }
    public DateOnly PaymentDate { get; init; }
    public PaymentDirection Direction { get; init; }
    public PaymentMethod Method { get; init; }
    public decimal Amount { get; init; }
    public string? Description { get; init; }
}

public sealed class StockMovement
{
    public long Id { get; private set; }
    public Guid CompanyId { get; init; }
    public Guid ProductId { get; init; }
    public Guid? InvoiceId { get; init; }
    public Guid? MockIncomingInvoiceId { get; init; }
    public DateOnly MovementDate { get; init; }
    public decimal QuantityChange { get; init; }
}
