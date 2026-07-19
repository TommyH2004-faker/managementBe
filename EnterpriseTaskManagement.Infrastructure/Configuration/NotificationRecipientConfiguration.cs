using EnterpriseTaskManagement.Domain.Entities.Notification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class NotificationRecipientConfiguration
    : IEntityTypeConfiguration<NotificationRecipient>
{
    public void Configure(EntityTypeBuilder<NotificationRecipient> builder)
    {
        builder.ToTable("NotificationRecipients");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.NotificationId)
            .IsRequired();

        builder.Property(x => x.EmployeeId)
            .IsRequired();

        builder.Property(x => x.DeliveredAt)
            .IsRequired();

        builder.Property(x => x.ReadAt);

        builder.Property(x => x.IsRead)
            .IsRequired();

        builder.Property(x => x.IsArchived)
            .IsRequired();

        builder.Property(x => x.IsDeleted)
            .IsRequired();

        // ==========================
        // Notification (1 - N)
        // ==========================

        builder.HasOne(x => x.Notification)
            .WithMany(x => x.Recipients)
            .HasForeignKey(x => x.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);

        // ==========================
        // Indexes
        // ==========================

        builder.HasIndex(x => x.NotificationId);

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.IsRead);

        builder.HasIndex(x => x.IsArchived);

        builder.HasIndex(x => x.IsDeleted);

        builder.HasIndex(x => x.DeliveredAt);

        builder.HasIndex(x => x.ReadAt);

        builder.HasIndex(x => new
        {
            x.NotificationId,
            x.EmployeeId
        })
        .IsUnique();
    }
}