using EnterpriseTaskManagement.Domain.Entities.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class EmployeeProfileConfiguration
    : IEntityTypeConfiguration<EmployeeProfile>
{
    public void Configure(EntityTypeBuilder<EmployeeProfile> builder)
    {
        builder.ToTable("EmployeeProfiles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.EmployeeCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.FullName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Email)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.DepartmentId)
            .IsRequired();

        builder.Property(x => x.PositionId)
            .IsRequired();

        builder.Property(x => x.JoinedDate);

        builder.Property(x => x.IsActive)
            .IsRequired();

        // ==========================
        // Department (N - 1)
        // ==========================

    builder.HasOne(x => x.Department)
        .WithMany()
        .HasForeignKey(x => x.DepartmentId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(x => x.Position)
        .WithMany()
        .HasForeignKey(x => x.PositionId)
        .OnDelete(DeleteBehavior.Restrict);

        // ==========================
        // Unique
        // ==========================

        builder.HasIndex(x => x.UserId)
            .IsUnique();

        builder.HasIndex(x => x.EmployeeCode)
            .IsUnique();

        builder.HasIndex(x => x.Email)
            .IsUnique();

        // ==========================
        // Indexes
        // ==========================

        builder.HasIndex(x => x.DepartmentId);

        builder.HasIndex(x => x.PositionId);

        builder.HasIndex(x => x.IsActive);

        builder.HasIndex(x => x.JoinedDate);

        builder.HasIndex(x => x.FullName);
        builder.HasOne(x => x.User)
        .WithOne(x => x.EmployeeProfile)
        .HasForeignKey<EmployeeProfile>(x => x.UserId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}