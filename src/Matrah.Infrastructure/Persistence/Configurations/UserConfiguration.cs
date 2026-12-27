using Matrah.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Matrah.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(u => u.FullName).IsRequired().HasMaxLength(150);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(150);
        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UX_Users_Email");

        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(u => u.Role).IsRequired().HasMaxLength(30).IsUnicode(false);
        builder.Property(u => u.RefreshTokenHash).HasMaxLength(128).IsUnicode(false);
        builder.HasIndex(u => u.RefreshTokenHash)
            .HasDatabaseName("IX_Users_RefreshTokenHash")
            .HasFilter("[RefreshTokenHash] IS NOT NULL");

        builder.Property(u => u.RefreshTokenExpiresAtUtc).HasPrecision(3);
        builder.Property(u => u.IsActive).HasDefaultValue(true);

        builder.Property(u => u.CreatedAtUtc).HasPrecision(3).IsRequired();
        builder.Property(u => u.UpdatedAtUtc).HasPrecision(3);
        builder.Property(u => u.RowVersion).IsRowVersion();

        builder.HasOne(u => u.Company)
            .WithMany(c => c.Users)
            .HasForeignKey(u => u.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
