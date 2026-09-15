using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class RoleConfiguration
    : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("Roles");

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

        builder.Property(x => x.Version)
               .HasDefaultValue(0);

       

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
        // PROPERTIES
        //==================================================

        builder.Property(x => x.DisplayName)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(x => x.Description)
               .HasMaxLength(1000)
               .IsRequired();



     

    

        builder.HasIndex(x => x.IsDeleted);

  

        //==================================================
        // RELATIONSHIPS
        //==================================================

        builder.HasMany(x => x.RolePermissions)
               .WithOne(x => x.Role)
               .HasForeignKey(x => x.RoleId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.UserRoles)
               .WithOne(x => x.Role)
               .HasForeignKey(x => x.RoleId)
               .OnDelete(DeleteBehavior.Restrict);

        //==================================================
        // DOMAIN EVENTS
        //==================================================

        builder.Ignore(x => x.DomainEvents);

        //==================================================
        // QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}