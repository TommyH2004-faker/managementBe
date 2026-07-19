using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class MessageDraftConfiguration
    : IEntityTypeConfiguration<MessageDraft>
{
    public void Configure(EntityTypeBuilder<MessageDraft> builder)
    {
        builder.ToTable("MessageDrafts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ConversationId)
            .IsRequired();

        builder.Property(x => x.EmployeeId)
            .IsRequired();

        builder.Property(x => x.MessageId)
            .IsRequired();

        builder.Property(x => x.Content)
            .HasMaxLength(5000)
            .IsRequired();

        builder.Property(x => x.LastModifiedAt)
            .IsRequired();

        // ==========================
        // Conversation
        // ==========================

        builder.HasOne(x => x.Conversation)
            .WithMany(x => x.Drafts)
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        // ==========================
        // Message
        // ==========================

        builder.HasOne(x => x.Message)
            .WithMany(x => x.Drafts)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        // ==========================
        // Index
        // ==========================

        builder.HasIndex(x => x.ConversationId);

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.MessageId);

        builder.HasIndex(x => new
        {
            x.ConversationId,
            x.EmployeeId
        });

        builder.HasIndex(x => x.LastModifiedAt);
    }
}