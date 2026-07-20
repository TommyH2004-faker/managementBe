using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.TaskManagement;

public sealed class TaskAssignmentConfiguration
    : IEntityTypeConfiguration<TaskAssignment>
{
    public void Configure(
        EntityTypeBuilder<TaskAssignment> builder)
    {
        builder.ToTable("TaskAssignments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.TaskId)
            .IsRequired();

        builder.Property(x => x.EmployeeId)
            .IsRequired();

        builder.Property(x => x.AssignedBy)
            .IsRequired();

        builder.Property(x => x.AssignedAt)
            .IsRequired();

        builder.Property(x => x.UnassignedAt);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => x.TaskId);

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.AssignedBy);

        builder.HasIndex(x => x.IsActive);

        // Một Task có nhiều Assignment
        builder.HasOne<Task>()
            .WithMany()
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // Không cho phép một nhân viên được assign nhiều lần
        // trong cùng một Task
        builder.HasIndex(x => new
        {
            x.TaskId,
            x.EmployeeId
        }).IsUnique();
    }
}