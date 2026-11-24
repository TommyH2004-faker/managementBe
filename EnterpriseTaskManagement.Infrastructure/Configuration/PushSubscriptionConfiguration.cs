using EnterpriseTaskManagement.Domain.Entities.Notification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class PushSubscriptionConfiguration : IEntityTypeConfiguration<PushSubscription>
{
    public void Configure(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.ToTable("PushSubscriptions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Endpoint)
            .HasMaxLength(2048)
            .IsRequired();

        builder.Property(x => x.P256dh)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(x => x.Auth)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(x => x.UserAgent)
            .HasMaxLength(512);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.FailureCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.HasIndex(x => x.Endpoint)
            .IsUnique();

        builder.HasIndex(x => x.UserId);
    }
}
