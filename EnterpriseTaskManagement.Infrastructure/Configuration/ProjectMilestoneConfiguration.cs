using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class ProjectMilestoneConfiguration 
    : IEntityTypeConfiguration<ProjectMilestone>
{
    public void Configure(
        EntityTypeBuilder<ProjectMilestone> builder)
    {
        builder.ToTable("ProjectMilestones");


        // Primary Key
        builder.HasKey(x => x.Id);



        // ProjectId
        builder.Property(x => x.ProjectId)
            .IsRequired();



        // Title
        builder.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();



        // Description
        builder.Property(x => x.Description)
            .HasMaxLength(1000)
            .IsRequired();



        // Date
        builder.Property(x => x.StartDate)
            .IsRequired();


        builder.Property(x => x.DueDate)
            .IsRequired();


        builder.Property(x => x.CompletedDate)
            .IsRequired(false);



        // Progress %
        builder.Property(x => x.Progress)
            .IsRequired();



        // Enum MilestoneStatus
        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();



        // Active flag
        builder.Property(x => x.IsActive)
            .IsRequired();



        /*
         * Index
         * tìm milestone theo project nhanh hơn
         */
        builder.HasIndex(x => x.ProjectId);



        /*
         * Project -> ProjectMilestone
         *
         * Hiện tại Project chưa có navigation
         * nên dùng shadow relationship
         */
        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);



        /*
         * BaseEntity / DomainEvent
         */
        builder.Ignore(x => x.DomainEvents);
    }
}