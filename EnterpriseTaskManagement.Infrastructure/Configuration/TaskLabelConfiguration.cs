using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.TaskManagement;

public sealed class TaskLabelConfiguration
    : IEntityTypeConfiguration<TaskLabel>
{
    public void Configure(EntityTypeBuilder<TaskLabel> builder)
    {
        builder.ToTable("TaskLabels");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // ========================
        // Foreign Keys
        // ========================

        builder.Property(x => x.TaskId)
            .IsRequired();

        builder.Property(x => x.LabelId)
            .IsRequired();

        // ========================
        // Properties
        // ========================

        builder.Property(x => x.AssignedAt)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // ========================
        // Indexes
        // ========================

        builder.HasIndex(x => x.TaskId);

        builder.HasIndex(x => x.LabelId);

        // ========================
        // TaskLabel -> TaskItem
        // ========================

        builder.HasOne<TaskItem>()
            .WithMany(x => x.TaskLabels)
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // ========================
        // TaskLabel -> Label
        // ========================

        builder.HasOne<Label>()
            .WithMany()
            .HasForeignKey(x => x.LabelId)
            .OnDelete(DeleteBehavior.Cascade);

        // ========================
        // Unique Active Label
        // ========================

       builder.HasIndex(x => new
        {
            x.TaskId,
            x.LabelId
        })
        .IsUnique()
        .HasFilter("\"IsActive\" = true");
    }
}