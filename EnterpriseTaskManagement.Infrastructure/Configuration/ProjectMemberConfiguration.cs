using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class ProjectMemberConfiguration
    : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(
        EntityTypeBuilder<ProjectMember> builder)
    {

        builder.ToTable("ProjectMembers");


        builder.HasKey(x => x.Id);


        builder.Property(x => x.ProjectId)
            .IsRequired();


        builder.Property(x => x.EmployeeId)
            .IsRequired();


        builder.Property(x => x.Role)
            .HasConversion<int>()
            .IsRequired();


        builder.Property(x => x.JoinedDate)
            .IsRequired();


        builder.Property(x => x.IsActive)
            .IsRequired();



        builder.HasIndex(x => new
        {
            x.ProjectId,
            x.EmployeeId
        })
        .IsUnique();



        builder.Ignore(x => x.DomainEvents);
    }
}