using Matrah.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Matrah.Infrastructure.Persistence.Configurations;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasDefaultValueSql("NEWSEQUENTIALID()");

        // Kritik MSSQL performansı: VKN/TCKN ASCII olduğu için VARCHAR(11) (.IsUnicode(false)) kullanılır.
        builder.Property(c => c.TaxNumber)
            .IsRequired()
            .HasMaxLength(11)
            .IsUnicode(false);

        builder.HasIndex(c => c.TaxNumber)
            .IsUnique()
            .HasDatabaseName("UX_Companies_TaxNumber");

        builder.Property(c => c.TaxIdType).IsRequired();
        builder.Property(c => c.Title).IsRequired().HasMaxLength(250);
        builder.Property(c => c.FirstName).HasMaxLength(100);
        builder.Property(c => c.LastName).HasMaxLength(100);
        builder.Property(c => c.TaxOffice).IsRequired().HasMaxLength(150);
        builder.Property(c => c.MersisNo).HasMaxLength(16).IsUnicode(false);
        builder.Property(c => c.TradeRegistryNo).HasMaxLength(50).IsUnicode(false);
        builder.Property(c => c.Address).IsRequired().HasMaxLength(500);
        builder.Property(c => c.District).IsRequired().HasMaxLength(100);
        builder.Property(c => c.City).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Country).IsRequired().HasMaxLength(100).HasDefaultValue("Türkiye");
        builder.Property(c => c.Email).HasMaxLength(150);
        builder.Property(c => c.Phone).HasMaxLength(30).IsUnicode(false);
        builder.Property(c => c.Website).HasMaxLength(200);
        builder.Property(c => c.Iban).HasMaxLength(34).IsUnicode(false);
        builder.Property(c => c.GibAlias).HasMaxLength(150);

        builder.Property(c => c.CreatedAtUtc).HasPrecision(3).IsRequired();
        builder.Property(c => c.UpdatedAtUtc).HasPrecision(3);
        builder.Property(c => c.RowVersion).IsRowVersion();
    }
}
