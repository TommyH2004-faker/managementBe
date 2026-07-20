using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.TaskManagement;

public sealed class TaskDependencyConfiguration
    : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(
        EntityTypeBuilder<TaskDependency> builder)
    {
        builder.ToTable("TaskDependencies");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.PredecessorTaskId)
            .IsRequired();

        builder.Property(x => x.SuccessorTaskId)
            .IsRequired();

        builder.Property(x => x.DependencyType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => x.PredecessorTaskId);

        builder.HasIndex(x => x.SuccessorTaskId);

        builder.HasIndex(x => x.DependencyType);

        builder.HasIndex(x => x.IsActive);

        // Không cho phép tạo trùng dependency
        builder.HasIndex(x => new
        {
            x.PredecessorTaskId,
            x.SuccessorTaskId
        }).IsUnique();

        // FK tới Task tiền nhiệm
        builder.HasOne<Task>()
            .WithMany()
            .HasForeignKey(x => x.PredecessorTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        // FK tới Task kế nhiệm
        builder.HasOne<Task>()
            .WithMany()
            .HasForeignKey(x => x.SuccessorTaskId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}