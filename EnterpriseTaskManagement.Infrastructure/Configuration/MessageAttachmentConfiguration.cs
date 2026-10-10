using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class MessageAttachmentConfiguration
    : IEntityTypeConfiguration<MessageAttachment>
{
    public void Configure(EntityTypeBuilder<MessageAttachment> builder)
    {
        builder.ToTable("MessageAttachments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // ConversationId
        builder.Property(x => x.ConversationId)
            .IsRequired();

        builder.HasIndex(x => x.ConversationId);

        // MessageId nullable:
        // Upload file trước -> MessageId = null
        // Gửi message thành công -> AttachToMessage()
        builder.Property(x => x.MessageId)
            .IsRequired(false);

        builder.HasIndex(x => x.MessageId);

        // File information
        builder.Property(x => x.FileName)
            .IsRequired()
            .HasMaxLength(MessageAttachment.MaxFileNameLength);

        builder.Property(x => x.OriginalFileName)
            .IsRequired()
            .HasMaxLength(MessageAttachment.MaxFileNameLength);

        builder.Property(x => x.StoragePath)
            .IsRequired()
            .HasMaxLength(MessageAttachment.MaxPathLength);

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(MessageAttachment.MaxContentTypeLength);

        builder.Property(x => x.FileSize)
            .IsRequired();

        // Media information
        builder.Property(x => x.ThumbnailPath)
            .IsRequired(false)
            .HasMaxLength(MessageAttachment.MaxPathLength);

        builder.Property(x => x.Width)
            .IsRequired(false);

        builder.Property(x => x.Height)
            .IsRequired(false);

        builder.Property(x => x.DurationSeconds)
            .IsRequired(false);

        // Upload information
        builder.Property(x => x.UploadedBy)
            .IsRequired();

        builder.Property(x => x.UploadedAt)
            .IsRequired();

        builder.Property(x => x.IsDeleted)
            .IsRequired();

        // MessageAttachment -> Message
        // MessageId nullable nên khi Message bị xóa vật lý,
        // attachment vẫn có thể tồn tại.
        builder.HasOne(x => x.Message)
            .WithMany(x => x.Attachments)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.SetNull);

        // MessageAttachment -> Conversation
        // Không navigation trong domain.
        builder.HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}