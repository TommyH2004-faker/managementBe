using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class PasswordResetTokenConfiguration
    : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("PasswordResetTokens");

        //==================================================
        // PRIMARY KEY
        //==================================================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==================================================
        // AUDIT
        //==================================================

        builder.Property(x => x.CreatedAt)
               .HasPrecision(3)
               .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt)
               .HasPrecision(3);

        builder.Property(x => x.UpdatedBy);

        builder.Property(x => x.DeletedAt)
               .HasPrecision(3);

        builder.Property(x => x.DeletedBy);

        builder.Property(x => x.IsDeleted)
               .HasDefaultValue(false);

        builder.Property(x => x.RowVersion)
               .IsRowVersion()
               .IsConcurrencyToken();

        //==================================================
        // PROPERTIES
        //==================================================

        builder.Property(x => x.Token)
               .HasMaxLength(512)
               .IsRequired();

        builder.Property(x => x.ExpiresAt)
               .HasPrecision(3)
               .IsRequired();

        builder.Property(x => x.IsUsed)
               .HasDefaultValue(false);

        builder.Property(x => x.UsedAt)
               .HasPrecision(3);

        // Computed Properties
        builder.Ignore(x => x.IsExpired);

        builder.Ignore(x => x.IsAvailable);

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.Token)
               .IsUnique();

        builder.HasIndex(x => x.ExpiresAt);

        builder.HasIndex(x => x.IsUsed);

        builder.HasIndex(x => x.IsDeleted);

        //==================================================
        // RELATIONSHIP
        //==================================================

        builder.HasOne(x => x.User)
               .WithMany(x => x.PasswordResetTokens)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        //==================================================
        // QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}