using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class LoginHistoryConfiguration
    : IEntityTypeConfiguration<LoginHistory>
{
    public void Configure(EntityTypeBuilder<LoginHistory> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("LoginHistories");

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

        builder.Property(x => x.IpAddress)
               .HasMaxLength(45) // IPv4 + IPv6
               .IsRequired();

        builder.Property(x => x.Device)
               .HasMaxLength(200);

        builder.Property(x => x.Browser)
               .HasMaxLength(100);

        builder.Property(x => x.OperatingSystem)
               .HasMaxLength(100);

        builder.Property(x => x.IsSuccess)
               .HasDefaultValue(false);

        builder.Property(x => x.FailureReason)
               .HasMaxLength(500);

        builder.Property(x => x.LoggedAt)
               .HasPrecision(3)
               .IsRequired();

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.LoggedAt);

        builder.HasIndex(x => x.IsSuccess);

        builder.HasIndex(x => x.IpAddress);

        builder.HasIndex(x => x.IsDeleted);

        //==================================================
        // RELATIONSHIP
        //==================================================

        builder.HasOne(x => x.User)
               .WithMany(x => x.LoginHistories)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        //==================================================
        // QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}