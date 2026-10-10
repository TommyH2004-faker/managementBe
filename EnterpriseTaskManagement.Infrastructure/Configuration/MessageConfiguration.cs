using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages");

        // Primary key
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // Conversation
        builder.Property(x => x.ConversationId)
            .IsRequired();

        // Sender = User.Id
        builder.Property(x => x.SenderId)
            .IsRequired();

        // Content
        // Image/File/Video/Audio có thể không có content,
        // nhưng domain lưu string.Empty thay vì null.
        builder.Property(x => x.Content)
            .IsRequired()
            .HasMaxLength(Message.ContentMaxLength);

        // Message type
        builder.Property(x => x.MessageType)
            .HasConversion<int>()
            .IsRequired();

        // Client idempotency key
        builder.Property(x => x.ClientMessageId)
            .IsRequired(false);

        // Reply
        builder.Property(x => x.ReplyToMessageId)
            .IsRequired(false);

        // Timestamps
        builder.Property(x => x.SentAt)
            .IsRequired();

        builder.Property(x => x.EditedAt)
            .IsRequired(false);

        builder.Property(x => x.DeletedAt)
            .IsRequired(false);

        builder.Property(x => x.DeletedBy)
            .IsRequired(false);

        // =========================
        // INDEXES
        // =========================

        // Load message history
        builder.HasIndex(x => new
        {
            x.ConversationId,
            x.SentAt
        });

        // Idempotency:
        // cùng conversation + sender + clientMessageId
        // không được tạo message trùng.
        builder.HasIndex(x => new
        {
            x.ConversationId,
            x.SenderId,
            x.ClientMessageId
        })
        .IsUnique();

        // =========================
        // RELATIONSHIPS
        // =========================

        // Message -> Conversation
        // Message không có navigation tới Conversation.
        builder.HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Message -> Reply Message
        // Message không có navigation tới message được reply.
        builder.HasOne<Message>()
            .WithMany()
            .HasForeignKey(x => x.ReplyToMessageId)
            .OnDelete(DeleteBehavior.SetNull);

        // Message -> Attachments
        builder.HasMany(x => x.Attachments)
            .WithOne(x => x.Message)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.SetNull);

        // Message -> Reactions
        builder.HasMany(x => x.Reactions)
            .WithOne(x => x.Message)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Restrict);

        // Message -> Mentions
        builder.HasMany(x => x.Mentions)
            .WithOne(x => x.Message)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}