using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.TaskManagement;

public sealed class TaskItemConfiguration
    : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("TaskItems");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // ========================
        // Project / Kanban
        // ========================

        builder.Property(x => x.ProjectId)
            .IsRequired();

        builder.Property(x => x.BoardId)
            .IsRequired();

        builder.Property(x => x.ColumnId)
            .IsRequired();

        // ========================
        // Parent Task
        // ========================

        builder.Property(x => x.ParentTaskId);

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(x => x.ParentTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        // ========================
        // Reporter
        // ========================

        builder.Property(x => x.ReporterId)
            .IsRequired();

        // ========================
        // Milestone
        // ========================

        builder.Property(x => x.MilestoneId);

        // ========================
        // Basic Information
        // ========================

        builder.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(4000)
            .HasDefaultValue(string.Empty)
            .IsRequired();

        // ========================
        // Enum
        // ========================

        builder.Property(x => x.TaskType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Priority)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        // ========================
        // Tracking / Kanban
        // ========================

        builder.Property(x => x.StoryPoint)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.EstimateHour)
            .HasPrecision(10, 2)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.Progress)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.Position)
            .HasDefaultValue(0)
            .IsRequired();

        // ========================
        // Schedule
        // ========================

        builder.Property(x => x.StartDate);

        builder.Property(x => x.DueDate);

        builder.Property(x => x.CompletedDate);

        // ========================
        // Archive
        // ========================

        builder.Property(x => x.IsArchived)
            .HasDefaultValue(false)
            .IsRequired();

        // ========================
        // Indexes
        // ========================

        builder.HasIndex(x => x.ProjectId);

        builder.HasIndex(x => x.BoardId);

        builder.HasIndex(x => x.ColumnId);

        builder.HasIndex(x => x.ParentTaskId);

        builder.HasIndex(x => x.ReporterId);

        builder.HasIndex(x => x.MilestoneId);

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.Priority);

        builder.HasIndex(x => x.TaskType);

        builder.HasIndex(x => x.IsArchived);

        builder.HasIndex(x => x.IsDeleted);

        // Optimistic Concurrency Control bằng cột hệ thống xmin của PostgreSQL (giữ nguyên shadow property khớp 100% snapshot migration)
        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.ColumnId,
            x.Position
        });

        builder.Navigation(x => x.Assignees)
            .HasField("_assignees")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Navigation(x => x.TaskLabels)
            .HasField("_taskLabels")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}