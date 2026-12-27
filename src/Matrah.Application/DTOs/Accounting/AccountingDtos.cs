using System.ComponentModel.DataAnnotations;
using Matrah.Domain.Entities;
using Matrah.Domain.Enums;

namespace Matrah.Application.DTOs.Accounting;

public sealed record Page<T>(IReadOnlyList<T> Items, int Total, int PageNumber, int PageSize);

public sealed record AccountRequest(
    [Required, StringLength(30)] string Code,
    [Required, StringLength(250)] string Title,
    [EnumDataType(typeof(AccountType))] AccountType AccountType,
    [Required, StringLength(11)] string TaxNumber,
    [StringLength(100)] string? FirstName,
    [StringLength(100)] string? LastName,
    [StringLength(150)] string? TaxOffice,
    [Required, StringLength(500)] string Address,
    [Required, StringLength(100)] string District,
    [Required, StringLength(100)] string City,
    [StringLength(100)] string? Country,
    [EmailAddress, StringLength(150)] string? Email,
    [StringLength(30)] string? Phone);

public sealed record AccountDto(
    Guid Id, string Code, string Title, AccountType AccountType, string TaxNumber, TaxIdType TaxIdType,
    string? FirstName, string? LastName, string? TaxOffice, string Address, string District, string City,
    string Country, string? Email, string? Phone, bool IsActive, bool IsMockTaxpayer = false, string? MockGibAlias = null);

public sealed record ProductRequest(
    [Required, StringLength(50)] string Sku,
    [Required, StringLength(250)] string Name,
    [EnumDataType(typeof(ProductType))] ProductType ProductType,
    [Required, StringLength(10)] string UnitCode,
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal UnitPrice,
    decimal VatRate,
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal? OpeningStock);

public sealed record ProductDto(
    Guid Id, string Sku, string Name, ProductType ProductType, string UnitCode,
    decimal UnitPrice, decimal VatRate, decimal StockQuantity, bool IsActive);

public sealed record InvoiceLineRequest(
    Guid ProductId,
    [Range(typeof(decimal), "0.0001", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal Quantity,
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal UnitPrice,
    [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal DiscountRate,
    decimal VatRate);

public sealed record InvoiceRequest(
    Guid AccountId,
    DateOnly IssueDate,
    DateOnly? DueDate,
    [StringLength(1000)] string? Notes,
    [Required, MaxLength(100)] InvoiceLineRequest[] Lines,
    [EnumDataType(typeof(InvoiceProfile))] InvoiceProfile Profile = InvoiceProfile.Basic,
    [EnumDataType(typeof(InvoiceKind))] InvoiceKind Kind = InvoiceKind.Sale,
    [StringLength(10)] string? VatTreatmentCode = null,
    Guid? OriginalInvoiceId = null);

public sealed record InvoiceLineDto(
    int LineNumber, Guid ProductId, string ItemName, string UnitCode, decimal Quantity, decimal UnitPrice,
    decimal DiscountRate, decimal DiscountAmount, decimal NetAmount, decimal VatRate, decimal VatAmount);

public sealed record InvoiceDto(
    Guid Id, Guid AccountId, string AccountTitle, DateOnly IssueDate, DateOnly? DueDate, string? Notes,
    string? InvoiceNumber, Guid? Ettn, InvoiceStatus Status, decimal TotalDiscount, decimal NetAmount,
    decimal VatAmount, decimal PayableAmount, decimal PaidAmount, IReadOnlyList<InvoiceLineDto> Lines,
    InvoiceProfile Profile, InvoiceKind Kind, string? VatTreatmentCode, decimal WithheldVatAmount,
    Guid? OriginalInvoiceId, bool ReturnFinalized);

public sealed record PaymentRequest(
    Guid RequestId, Guid AccountId, Guid? InvoiceId, DateOnly PaymentDate,
    [EnumDataType(typeof(PaymentDirection))] PaymentDirection Direction,
    [EnumDataType(typeof(PaymentMethod))] PaymentMethod Method,
    [Range(typeof(decimal), "0.01", "100000000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal Amount,
    [StringLength(400)] string? Description);

public sealed record PaymentDto(
    Guid Id, Guid AccountId, Guid? InvoiceId, DateOnly PaymentDate, PaymentDirection Direction,
    PaymentMethod Method, decimal Amount, string? Description);

public sealed record StatementRow(
    long Id, DateOnly TransactionDate, int TransactionType, string Description,
    decimal Debit, decimal Credit, decimal RunningBalance);

public sealed record StatementDto(
    decimal OpeningBalance, decimal ClosingBalance, IReadOnlyList<StatementRow> Entries);
