using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class UserRoleConfiguration
    : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("UserRoles");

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

        builder.Property(x => x.IsPrimary)
               .HasDefaultValue(false);

        builder.Property(x => x.AssignedBy);

        builder.Property(x => x.AssignedAt)
               .HasPrecision(3)
               .IsRequired();

        builder.Property(x => x.ExpiredAt)
               .HasPrecision(3);

        builder.Ignore(x => x.IsExpired);

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.RoleId);

        builder.HasIndex(x => x.IsPrimary);

        builder.HasIndex(x => x.ExpiredAt);

        builder.HasIndex(x => x.IsDeleted);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.RoleId
        }).IsUnique();

        //==================================================
        // RELATIONSHIPS
        //==================================================

        builder.HasOne(x => x.User)
               .WithMany(x => x.UserRoles)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Role)
               .WithMany(x => x.UserRoles)
               .HasForeignKey(x => x.RoleId)
               .OnDelete(DeleteBehavior.Restrict);

        //==================================================
        // QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}