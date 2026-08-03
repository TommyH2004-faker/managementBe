using EnterpriseTaskManagement.Domain.Entities.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class PermissionConfiguration
    : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("Permissions");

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

        //==================================================
        // VALUE OBJECT
        //==================================================

        builder.OwnsOne(x => x.Code, code =>
        {
            code.Property(x => x.Value)
                .HasColumnName("Code")
                .HasColumnType("varchar(100)")
                .HasMaxLength(100)
                .IsRequired();

            code.HasIndex(x => x.Value)
                .IsUnique();
        });

        //==================================================
        // MODULE & ACTION
        //==================================================

        builder.Property(x => x.Module)
               .HasColumnType("varchar(50)")
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(x => x.Action)
               .HasColumnType("varchar(100)")
               .HasMaxLength(100)
               .IsRequired();

        //==================================================
        // PROPERTIES
        //==================================================

        builder.Property(x => x.DisplayName)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(x => x.Description)
               .HasMaxLength(1000)
               .IsRequired();

        builder.Property(x => x.IsSystem)
               .HasDefaultValue(true);

        builder.Property(x => x.IsActive)
               .HasDefaultValue(true);

        //==================================================
        // INDEXES
        //==================================================

        builder.OwnsOne(x => x.Code, code =>
       {
       code.Property(x => x.Value)
              .HasColumnName("Code")
              .HasColumnType("varchar(100)")
              .HasMaxLength(100)
              .IsRequired();

       code.HasIndex(x => x.Value)
              .IsUnique();
       });

        builder.HasIndex(x => x.Module);

        builder.HasIndex(x => x.Action);

        builder.HasIndex(x => new
        {
            x.Module,
            x.Action
        }).IsUnique();

        builder.HasIndex(x => x.IsSystem);

        builder.HasIndex(x => x.IsActive);

        builder.HasIndex(x => x.IsDeleted);

        //==================================================
        // RELATIONSHIP
        //==================================================

        builder.HasMany(x => x.RolePermissions)
               .WithOne(x => x.Permission)
               .HasForeignKey(x => x.PermissionId)
               .OnDelete(DeleteBehavior.Cascade);

        //==================================================
        // QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}