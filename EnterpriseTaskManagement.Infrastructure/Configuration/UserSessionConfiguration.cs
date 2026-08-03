using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class UserSessionConfiguration
    : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.CreatedAt)
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .HasPrecision(3);

        builder.Property(x => x.DeletedAt)
            .HasPrecision(3);

        builder.Property(x => x.SessionToken)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.IpAddress)
            .HasMaxLength(45)
            .IsRequired();

        builder.Property(x => x.Device)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Browser)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.OperatingSystem)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.UserAgent)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.Fingerprint)
            .HasMaxLength(500);

        builder.Property(x => x.RevokedReason)
            .HasMaxLength(500);

        builder.Property(x => x.StartedAt)
            .HasPrecision(3);

        builder.Property(x => x.LastActivityAt)
            .HasPrecision(3);

        builder.Property(x => x.ExpiredAt)
            .HasPrecision(3);

        builder.Property(x => x.RevokedAt)
            .HasPrecision(3);

        builder.Ignore(x => x.IsActive);

        builder.Ignore(x => x.IsExpired);

        // =============================
        // Indexes
        // =============================

        builder.HasIndex(x => x.SessionToken)
            .IsUnique();

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.IsRevoked
        });

        builder.HasIndex(x => x.ExpiredAt);

        builder.HasIndex(x => x.LastActivityAt);

        // =============================
        // Relationships
        // =============================

        builder.HasOne(x => x.User)
            .WithMany(x => x.UserSessions)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.RefreshTokens)
            .WithOne(x => x.UserSession)
            .HasForeignKey(x => x.UserSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}