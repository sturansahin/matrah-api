using Matrah.Domain.Common;
using Matrah.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Matrah.Infrastructure.Persistence;

internal static class AccountingModel
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<Account>(b =>
        {
            b.ToTable("Accounts");
            WithVersion(b);
            b.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
            b.HasAlternateKey(e => new { e.CompanyId, e.Id });
            b.HasIndex(e => new { e.CompanyId, e.Code }).IsUnique();
            b.HasIndex(e => new { e.CompanyId, e.TaxNumber }).IsUnique();
            b.Property(e => e.Code).HasMaxLength(30).IsUnicode(false);
            b.Property(e => e.TaxNumber).HasMaxLength(11).IsUnicode(false);
            b.Property(e => e.Title).HasMaxLength(250);
            b.Property(e => e.FirstName).HasMaxLength(100);
            b.Property(e => e.LastName).HasMaxLength(100);
            b.Property(e => e.TaxOffice).HasMaxLength(150);
            b.Property(e => e.Address).HasMaxLength(500);
            b.Property(e => e.District).HasMaxLength(100);
            b.Property(e => e.City).HasMaxLength(100);
            b.Property(e => e.Country).HasMaxLength(100);
            b.Property(e => e.Email).HasMaxLength(150);
            b.Property(e => e.Phone).HasMaxLength(30).IsUnicode(false);
        });

        model.Entity<Product>(b =>
        {
            b.ToTable("Products", t => t.HasCheckConstraint("CK_Products_Amounts", "[StockQuantity] >= 0 AND [UnitPrice] >= 0"));
            WithVersion(b);
            b.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
            b.HasAlternateKey(e => new { e.CompanyId, e.Id });
            b.HasIndex(e => new { e.CompanyId, e.Sku }).IsUnique();
            b.Property(e => e.Sku).HasMaxLength(50).IsUnicode(false);
            b.Property(e => e.Name).HasMaxLength(250);
            b.Property(e => e.UnitCode).HasMaxLength(10).IsUnicode(false);
            b.Property(e => e.UnitPrice).HasPrecision(18, 4);
            b.Property(e => e.StockQuantity).HasPrecision(18, 4);
            b.Property(e => e.VatRate).HasPrecision(5, 2);
        });

        model.Entity<Invoice>(b =>
        {
            b.ToTable("Invoices");
            WithVersion(b);
            b.HasAlternateKey(e => new { e.CompanyId, e.Id });
            b.HasOne<Account>().WithMany().HasForeignKey(e => new { e.CompanyId, e.AccountId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(e => e.Lines).WithOne().HasForeignKey(e => e.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(e => new { e.CompanyId, e.InvoiceNumber }).IsUnique().HasFilter("[InvoiceNumber] IS NOT NULL");
            b.HasIndex(e => e.Ettn).IsUnique().HasFilter("[Ettn] IS NOT NULL");
            b.HasIndex(e => new { e.CompanyId, e.IssueDate, e.Id });
            b.Property(e => e.InvoiceNumber).HasMaxLength(16).IsUnicode(false);
            b.Property(e => e.Notes).HasMaxLength(1000);
            b.Property(e => e.AllowanceTotalAmount).HasPrecision(18, 2);
            b.Property(e => e.TaxExclusiveAmount).HasPrecision(18, 2);
            b.Property(e => e.TotalVatAmount).HasPrecision(18, 2);
            b.Property(e => e.PayableAmount).HasPrecision(18, 2);
            b.Property(e => e.PaidAmount).HasPrecision(18, 2);
            b.Property(e => e.WithheldVatAmount).HasPrecision(18, 2);
            b.Property(e => e.WithholdingPercent).HasPrecision(5, 2);
            b.Property(e => e.VatTreatmentCode).HasMaxLength(10).IsUnicode(false);
            b.Property(e => e.OriginalInvoiceNumber).HasMaxLength(16).IsUnicode(false);
            b.HasOne<Invoice>().WithMany()
                .HasForeignKey(e => new { e.CompanyId, e.OriginalInvoiceId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(e => new { e.CompanyId, e.OriginalInvoiceId }).IsUnique()
                .HasFilter("[OriginalInvoiceId] IS NOT NULL AND [Status] = 1");
        });

        model.Entity<InvoiceLine>(b =>
        {
            b.ToTable("InvoiceLines");
            b.Property(e => e.Id).ValueGeneratedNever();
            b.HasIndex(e => new { e.InvoiceId, e.LineNumber }).IsUnique();
            b.HasOne<Product>().WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.ItemName).HasMaxLength(250);
            b.Property(e => e.UnitCode).HasMaxLength(10).IsUnicode(false);
            b.Property(e => e.Quantity).HasPrecision(18, 4);
            b.Property(e => e.UnitPrice).HasPrecision(18, 4);
            b.Property(e => e.DiscountRate).HasPrecision(5, 2);
            b.Property(e => e.DiscountAmount).HasPrecision(18, 2);
            b.Property(e => e.LineExtensionAmount).HasPrecision(18, 2);
            b.Property(e => e.VatRate).HasPrecision(5, 2);
            b.Property(e => e.VatAmount).HasPrecision(18, 2);
        });

        model.Entity<InvoiceSequence>(b =>
        {
            b.ToTable("InvoiceSequences");
            b.HasKey(e => new { e.CompanyId, e.Prefix, e.Year });
            b.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.Prefix).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        });

        model.Entity<Payment>(b =>
        {
            b.ToTable("Payments");
            WithVersion(b);
            b.HasAlternateKey(e => new { e.CompanyId, e.Id });
            b.HasIndex(e => new { e.CompanyId, e.RequestId }).IsUnique();
            b.HasIndex(e => new { e.CompanyId, e.PaymentDate, e.Id });
            b.HasOne<Account>().WithMany().HasForeignKey(e => new { e.CompanyId, e.AccountId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Invoice>().WithMany().HasForeignKey(e => new { e.CompanyId, e.InvoiceId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.Amount).HasPrecision(18, 2);
            b.Property(e => e.Description).HasMaxLength(400);
        });

        model.Entity<AccountTransaction>(b =>
        {
            b.ToTable("AccountTransactions");
            b.HasIndex(e => new { e.CompanyId, e.AccountId, e.TransactionDate, e.Id });
            b.HasIndex(e => new { e.CompanyId, e.PaymentId }).IsUnique().HasFilter("[PaymentId] IS NOT NULL");
            b.HasOne<Account>().WithMany().HasForeignKey(e => new { e.CompanyId, e.AccountId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Invoice>().WithMany().HasForeignKey(e => new { e.CompanyId, e.InvoiceId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Payment>().WithMany().HasForeignKey(e => new { e.CompanyId, e.PaymentId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MockIncomingInvoice>().WithMany().HasForeignKey(e => new { e.CompanyId, e.MockIncomingInvoiceId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.Debit).HasPrecision(18, 2);
            b.Property(e => e.Credit).HasPrecision(18, 2);
            b.Property(e => e.Description).HasMaxLength(400);
        });

        model.Entity<MockIncomingInvoice>(b =>
        {
            b.ToTable("MockIncomingInvoices");
            WithVersion(b);
            b.HasAlternateKey(e => new { e.CompanyId, e.Id });
            b.HasIndex(e => new { e.CompanyId, e.RequestId }).IsUnique();
            b.HasIndex(e => e.Ettn).IsUnique();
            b.HasIndex(e => new { e.CompanyId, e.ReceivedAtUtc, e.Id });
            b.HasOne<Product>().WithMany().HasForeignKey(e => new { e.CompanyId, e.ProductId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Account>().WithMany().HasForeignKey(e => new { e.CompanyId, e.SupplierAccountId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.InvoiceNumber).HasMaxLength(16).IsUnicode(false);
            b.Property(e => e.SupplierTaxNumber).HasMaxLength(11).IsUnicode(false);
            b.Property(e => e.SupplierTitle).HasMaxLength(250);
            b.Property(e => e.ProductName).HasMaxLength(250);
            b.Property(e => e.Quantity).HasPrecision(18, 4);
            b.Property(e => e.PayableAmount).HasPrecision(18, 2);
        });

        model.Entity<MockGibEnvelope>(b =>
        {
            b.ToTable("MockGibEnvelopes");
            WithVersion(b);
            b.HasIndex(e => new { e.CompanyId, e.InvoiceId }).IsUnique();
            b.Property(e => e.InvoiceNumber).HasMaxLength(16).IsUnicode(false);
            b.HasOne<Invoice>().WithMany().HasForeignKey(e => new { e.CompanyId, e.InvoiceId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(e => e.Events).WithOne().HasForeignKey(e => e.EnvelopeId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<MockGibEvent>(b =>
        {
            b.ToTable("MockGibEvents");
            b.Property(e => e.Message).HasMaxLength(240);
            b.HasIndex(e => new { e.EnvelopeId, e.StatusCode }).IsUnique();
        });

        model.Entity<XsltTemplate>(b =>
        {
            b.ToTable("XsltTemplates");
            WithVersion(b);
            b.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(e => new { e.CompanyId, e.Name }).IsUnique();
            b.Property(e => e.Name).HasMaxLength(100);
            b.Property(e => e.Heading).HasMaxLength(100);
            b.Property(e => e.Iban).HasMaxLength(26).IsUnicode(false);
        });

        model.Entity<StockMovement>(b =>
        {
            b.ToTable("StockMovements");
            b.HasOne<Product>().WithMany().HasForeignKey(e => new { e.CompanyId, e.ProductId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Invoice>().WithMany().HasForeignKey(e => new { e.CompanyId, e.InvoiceId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MockIncomingInvoice>().WithMany().HasForeignKey(e => new { e.CompanyId, e.MockIncomingInvoiceId })
                .HasPrincipalKey(e => new { e.CompanyId, e.Id }).OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.QuantityChange).HasPrecision(18, 4);
        });
    }

    private static void WithVersion<TEntity>(EntityTypeBuilder<TEntity> builder) where TEntity : BaseEntity
    {
        builder.Property(e => e.RowVersion).IsRowVersion();
    }
}
