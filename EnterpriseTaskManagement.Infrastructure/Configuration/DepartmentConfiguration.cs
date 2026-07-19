using EnterpriseTaskManagement.Domain.Entities.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class DepartmentConfiguration
    : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.ManagerUserId);

        builder.Property(x => x.IsActive)
            .IsRequired();

        // ==========================
        // Unique
        // ==========================

        builder.HasIndex(x => x.Code)
            .IsUnique();

        // ==========================
        // Indexes
        // ==========================

        builder.HasIndex(x => x.Name);

        builder.HasIndex(x => x.ManagerUserId);

        builder.HasIndex(x => x.IsActive);
    }
}