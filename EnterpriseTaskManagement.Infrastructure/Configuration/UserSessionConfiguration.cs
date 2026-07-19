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

        builder.Property(x => x.CreatedAt).HasPrecision(3);

        builder.Property(x => x.UpdatedAt).HasPrecision(3);

        builder.Property(x => x.DeletedAt).HasPrecision(3);

        builder.Property(x => x.RowVersion)
               .IsRowVersion();

        builder.Property(x => x.SessionId)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(x => x.IpAddress)
               .HasMaxLength(45);

        builder.Property(x => x.Device)
               .HasMaxLength(200);

        builder.Property(x => x.Browser)
               .HasMaxLength(100);

        builder.Property(x => x.OperatingSystem)
               .HasMaxLength(100);

        builder.Property(x => x.StartedAt)
               .HasPrecision(3);

        builder.Property(x => x.ExpiredAt)
               .HasPrecision(3);

        builder.Property(x => x.RevokedAt)
               .HasPrecision(3);

        builder.Ignore(x => x.IsActive);

        builder.HasIndex(x => x.SessionId).IsUnique();

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.IsRevoked);

        builder.HasOne(x => x.User)
               .WithMany()
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}