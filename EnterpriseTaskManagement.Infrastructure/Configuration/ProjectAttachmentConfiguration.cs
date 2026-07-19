using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.ProjectManagement;

public sealed class ProjectAttachmentConfiguration 
    : IEntityTypeConfiguration<ProjectAttachment>
{
    public void Configure(
        EntityTypeBuilder<ProjectAttachment> builder)
    {

        builder.ToTable("ProjectAttachments");


        builder.HasKey(x => x.Id);


        builder.Property(x => x.Id)
            .ValueGeneratedNever();



        builder.Property(x => x.ProjectId)
            .IsRequired();



        builder.Property(x => x.FileName)
            .HasMaxLength(255)
            .IsRequired();



        builder.Property(x => x.OriginalFileName)
            .HasMaxLength(255)
            .IsRequired();



        builder.Property(x => x.FileUrl)
            .HasMaxLength(500)
            .IsRequired();



        builder.Property(x => x.ContentType)
            .HasMaxLength(100)
            .IsRequired();



        builder.Property(x => x.FileSize)
            .IsRequired();



        builder.Property(x => x.UploadedBy)
            .IsRequired();



        builder.Property(x => x.UploadedAt)
            .IsRequired();



        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(false)
            .IsRequired();



        /*
         * Project 1 ---- N ProjectAttachment
         */

        builder.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);



        builder.HasIndex(x => x.ProjectId);

        builder.HasIndex(x => x.UploadedBy);

        builder.HasIndex(x => x.IsDeleted);
    }
}