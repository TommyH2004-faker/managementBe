using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.TaskManagement;

public sealed class TaskActivityConfiguration
    : IEntityTypeConfiguration<TaskActivity>
{
    public void Configure(
        EntityTypeBuilder<TaskActivity> builder)
    {
        builder.ToTable("TaskActivities");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.TaskId)
            .IsRequired();

        builder.Property(x => x.EmployeeId)
            .IsRequired();

        builder.Property(x => x.ActivityType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasIndex(x => x.TaskId);

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.ActivityType);

        builder.HasIndex(x => x.CreatedAt);

        // FK -> Task
        builder.HasOne<Task>()
            .WithMany()
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}