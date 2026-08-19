using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.ProjectManagement;

public sealed class ProjectInvitationConfiguration
    : IEntityTypeConfiguration<ProjectInvitation>
{
    public void Configure(EntityTypeBuilder<ProjectInvitation> builder)
    {
        builder.ToTable("ProjectInvitations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProjectId)
            .IsRequired();

        builder.Property(x => x.InvitedByUserId)
            .IsRequired();

        builder.Property(x => x.RoleId)
            .IsRequired();

        builder.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(320);

        builder.Property(x => x.Token)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.ExpiresAt)
            .IsRequired();

        builder.Property(x => x.IsAccepted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.AcceptedAt)
            .IsRequired(false);

        // Project 1 --- N ProjectInvitation
        builder.HasOne(x => x.Project)
            .WithMany(x => x.ProjectInvitations)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // User 1 --- N ProjectInvitation
        // Người gửi invitation
        builder.HasOne(x => x.InvitedByUser)
            .WithMany(x => x.SentProjectInvitations)
            .HasForeignKey(x => x.InvitedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Role 1 --- N ProjectInvitation
        builder.HasOne(x => x.Role)
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        // Token phải unique
        builder.HasIndex(x => x.Token)
            .IsUnique();

        // Tìm invitation theo Project
        builder.HasIndex(x => x.ProjectId);

        // Tìm invitation theo email
        builder.HasIndex(x => x.Email);

        // Tìm invitation của một người gửi
        builder.HasIndex(x => x.InvitedByUserId);
    }
}