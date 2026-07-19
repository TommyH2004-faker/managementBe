using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class MessageAttachmentConfiguration
    : IEntityTypeConfiguration<MessageAttachment>
{
    public void Configure(EntityTypeBuilder<MessageAttachment> builder)
    {
        //--------------------------------------------------
        // TABLE
        //--------------------------------------------------

        builder.ToTable("MessageAttachments");

        //--------------------------------------------------
        // PRIMARY KEY
        //--------------------------------------------------

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //--------------------------------------------------
        // FOREIGN KEY
        //--------------------------------------------------

        builder.Property(x => x.MessageId)
               .IsRequired();

        builder.Property(x => x.UploadedBy)
               .IsRequired();

        //--------------------------------------------------
        // FILE INFORMATION
        //--------------------------------------------------

        builder.Property(x => x.FileName)
               .HasMaxLength(255)
               .IsRequired();

        builder.Property(x => x.OriginalFileName)
               .HasMaxLength(255)
               .IsRequired();

        builder.Property(x => x.FileUrl)
               .HasMaxLength(1000)
               .IsRequired();

        builder.Property(x => x.ContentType)
               .HasMaxLength(150)
               .IsRequired();

        builder.Property(x => x.FileSize)
               .IsRequired();

        //--------------------------------------------------
        // IMAGE / VIDEO METADATA
        //--------------------------------------------------

        builder.Property(x => x.ThumbnailUrl)
               .HasMaxLength(1000);

        builder.Property(x => x.Width);

        builder.Property(x => x.Height);

        builder.Property(x => x.Duration);

        //--------------------------------------------------
        // STATUS
        //--------------------------------------------------

        builder.Property(x => x.UploadedAt)
               .IsRequired();

        builder.Property(x => x.IsDeleted)
               .HasDefaultValue(false);

        //--------------------------------------------------
        // INDEXES
        //--------------------------------------------------

        builder.HasIndex(x => x.MessageId);

        builder.HasIndex(x => x.UploadedBy);

        builder.HasIndex(x => x.UploadedAt);

        builder.HasIndex(x => x.ContentType);

        builder.HasIndex(x => x.IsDeleted);

        //--------------------------------------------------
        // RELATIONSHIP
        //--------------------------------------------------

        builder.HasOne(x => x.Message)
               .WithMany(x => x.Attachments)
               .HasForeignKey(x => x.MessageId)
               .OnDelete(DeleteBehavior.Cascade);

        //--------------------------------------------------
        // IGNORE
        //--------------------------------------------------

        builder.Ignore(x => x.DomainEvents);
    }
}