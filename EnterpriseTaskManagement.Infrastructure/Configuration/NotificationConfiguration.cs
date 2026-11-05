using EnterpriseTaskManagement.Domain.Entities.Notification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class NotificationConfiguration
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Title)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.Content)
            .HasMaxLength(5000)
            .IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Priority)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .IsRequired();

        builder.Property(x => x.CorrelationId)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.PublishedAt);

        builder.Property(x => x.TaskId)
            .IsRequired(false);

        builder.Property(x => x.ProjectId)
            .IsRequired(false);

        builder.Property(x => x.BoardId)
            .IsRequired(false);

        builder.Property(x => x.NotificationCode)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(x => x.DeduplicationKey)
            .HasMaxLength(300)
            .IsRequired(false);

        // ==========================
        // Notification -> Recipients
        // ==========================

        builder.HasMany(x => x.Recipients)
            .WithOne(x => x.Notification)
            .HasForeignKey(x => x.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);

        // ==========================
        // Indexes
        // ==========================

        builder.HasIndex(x => x.Type);

        builder.HasIndex(x => x.Priority);

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.CreatedBy);

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => x.PublishedAt);

        builder.HasIndex(x => x.CorrelationId);

        builder.HasIndex(x => x.TaskId);

        builder.HasIndex(x => x.ProjectId);

        builder.HasIndex(x => x.NotificationCode);

        builder.HasIndex(x => x.DeduplicationKey)
            .IsUnique()
            .HasFilter("\"DeduplicationKey\" IS NOT NULL");
    }
}