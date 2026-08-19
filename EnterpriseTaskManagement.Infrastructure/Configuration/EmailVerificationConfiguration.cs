using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class EmailVerificationConfiguration
    : IEntityTypeConfiguration<EmailVerification>
{
    public void Configure(EntityTypeBuilder<EmailVerification> builder)
    {
        builder.ToTable("EmailVerifications");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(320);

        builder.Property(x => x.Token)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.ExpiresAt)
            .IsRequired();

        builder.Property(x => x.IsVerified)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.VerifiedAt)
            .IsRequired(false);

        // User 1 --- N EmailVerification
        builder.HasOne(x => x.User)
            .WithMany(x => x.EmailVerifications)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Token phải unique
        builder.HasIndex(x => x.Token)
            .IsUnique();

        // Tìm verification theo UserId
        builder.HasIndex(x => x.UserId);

        // Hỗ trợ query theo email
        builder.HasIndex(x => x.Email);
    }
}