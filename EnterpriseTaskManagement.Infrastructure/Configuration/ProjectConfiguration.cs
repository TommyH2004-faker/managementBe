using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.ProjectManagement;

public sealed class ProjectConfiguration 
    : IEntityTypeConfiguration<Project>
{
    public void Configure(
        EntityTypeBuilder<Project> builder)
    {

        builder.ToTable("Projects");


        builder.HasKey(x => x.Id);



        builder.Property(x => x.Id)
            .ValueGeneratedNever();



        builder.Property(x => x.Code)
            .HasMaxLength(50)
            .IsRequired();


        builder.HasIndex(x => x.Code)
            .IsUnique();



        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();



        builder.Property(x => x.Description)
            .HasMaxLength(1000)
            .HasDefaultValue(string.Empty);



        builder.Property(x => x.DepartmentId)
            .IsRequired();



        builder.Property(x => x.ManagerId)
            .IsRequired();



        builder.Property(x => x.StartDate)
            .IsRequired();



        builder.Property(x => x.EndDate);



        builder.Property(x => x.Priority)
            .HasConversion<int>()
            .IsRequired();



        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();



        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.StatusReason)
            .HasMaxLength(1000);

        builder.HasMany(x => x.StatusHistory)
            .WithOne()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);



        /*
         * Project Aggregate
         * 
         * Project
         *    |
         *    | 1 - N
         *    |
         * KanbanBoard
         */

        builder.HasMany(x => x.KanbanBoards)
            .WithOne(x => x.Project)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.DepartmentId);

        builder.HasIndex(x => x.ManagerId);

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.IsActive);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}