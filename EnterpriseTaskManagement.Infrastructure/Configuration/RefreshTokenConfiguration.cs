using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class RefreshTokenConfiguration
    : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("RefreshTokens");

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
               .HasColumnType("varchar(512)")
               .HasMaxLength(512)
               .IsRequired();

        builder.Property(x => x.ExpiresAt)
               .HasPrecision(3)
               .IsRequired();

        builder.Property(x => x.IsRevoked)
               .HasDefaultValue(false);

        builder.Property(x => x.RevokedAt)
               .HasPrecision(3);

        builder.Property(x => x.CreatedByIp)
               .HasColumnType("varchar(45)")
               .HasMaxLength(45)
               .IsRequired();

        builder.Property(x => x.RevokedByIp)
               .HasColumnType("varchar(45)")
               .HasMaxLength(45);

        builder.Property(x => x.ReplacedByToken)
               .HasColumnType("varchar(512)")
               .HasMaxLength(512);

        builder.Property(x => x.ReasonRevoked)
               .HasMaxLength(500);

        //==================================================
        // COMPUTED PROPERTIES
        //==================================================

        builder.Ignore(x => x.IsExpired);

        builder.Ignore(x => x.IsActive);

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.Token)
               .IsUnique();

        builder.HasIndex(x => x.ExpiresAt);

        builder.HasIndex(x => x.IsRevoked);

        builder.HasIndex(x => x.IsDeleted);

        builder.HasIndex(x => x.CreatedByIp);

        //==================================================
        // RELATIONSHIPS
        //==================================================

        builder.HasOne(x => x.User)
               .WithMany(x => x.RefreshTokens)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        //==================================================
        // QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}