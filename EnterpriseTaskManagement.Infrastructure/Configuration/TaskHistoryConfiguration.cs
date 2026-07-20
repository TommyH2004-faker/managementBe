using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.TaskManagement;

public sealed class TaskHistoryConfiguration
    : IEntityTypeConfiguration<TaskHistory>
{
    public void Configure(
        EntityTypeBuilder<TaskHistory> builder)
    {
        builder.ToTable("TaskHistories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.TaskId)
            .IsRequired();

        builder.Property(x => x.HistoryType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.PropertyName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.OldValue)
            .HasMaxLength(2000);

        builder.Property(x => x.NewValue)
            .HasMaxLength(2000);

        builder.Property(x => x.ChangedBy)
            .IsRequired();

        builder.Property(x => x.ChangedAt)
            .IsRequired();

        builder.HasIndex(x => x.TaskId);

        builder.HasIndex(x => x.ChangedBy);

        builder.HasIndex(x => x.HistoryType);

        builder.HasIndex(x => x.ChangedAt);

        builder.HasOne<Task>()
            .WithMany()
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}