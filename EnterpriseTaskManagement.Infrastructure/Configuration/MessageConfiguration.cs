using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class MessageConfiguration
    : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        //----------------------------------------------------
        // TABLE
        //----------------------------------------------------

        builder.ToTable("Messages");

        //----------------------------------------------------
        // KEY
        //----------------------------------------------------

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //----------------------------------------------------
        // FK
        //----------------------------------------------------

        builder.Property(x => x.ConversationId)
               .IsRequired();

        builder.Property(x => x.SenderId)
               .IsRequired();

        builder.Property(x => x.ReplyToMessageId);

        builder.Property(x => x.ForwardFromMessageId);

        builder.Property(x => x.ForwardFromConversationId);

        //----------------------------------------------------
        // CONTENT
        //----------------------------------------------------

        builder.Property(x => x.Content)
               .HasMaxLength(5000)
               .IsRequired();

        builder.Property(x => x.MessageType)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        //----------------------------------------------------
        // TIME
        //----------------------------------------------------

        builder.Property(x => x.SentAt)
               .IsRequired();

        builder.Property(x => x.EditedAt);

        //----------------------------------------------------
        // STATUS
        //----------------------------------------------------

        builder.Property(x => x.IsEdited)
               .HasDefaultValue(false);

        builder.Property(x => x.IsDeleted)
               .HasDefaultValue(false);

        builder.Property(x => x.IsPinned)
               .HasDefaultValue(false);

        builder.Property(x => x.ReactionCount)
               .HasDefaultValue(0);

        //----------------------------------------------------
        // INDEX
        //----------------------------------------------------

        builder.HasIndex(x => x.ConversationId);

        builder.HasIndex(x => x.SenderId);

        builder.HasIndex(x => x.SentAt);

        builder.HasIndex(x => x.MessageType);

        builder.HasIndex(x => x.IsDeleted);

        builder.HasIndex(x => x.IsPinned);

        builder.HasIndex(x => x.ReplyToMessageId);

        //----------------------------------------------------
        // RELATIONSHIP
        //----------------------------------------------------

        builder.HasOne(x => x.Conversation)
               .WithMany(x => x.Messages)
               .HasForeignKey(x => x.ConversationId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ReplyToMessage)
               .WithMany()
               .HasForeignKey(x => x.ReplyToMessageId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ForwardFromMessage)
               .WithMany()
               .HasForeignKey(x => x.ForwardFromMessageId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Attachments)
               .WithOne(x => x.Message)
               .HasForeignKey(x => x.MessageId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Reads)
               .WithOne(x => x.Message)
               .HasForeignKey(x => x.MessageId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Reactions)
               .WithOne(x => x.Message)
               .HasForeignKey(x => x.MessageId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Mentions)
               .WithOne(x => x.Message)
               .HasForeignKey(x => x.MessageId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Drafts)
               .WithOne(x => x.Message)
               .HasForeignKey(x => x.MessageId)
               .OnDelete(DeleteBehavior.Cascade);

        //----------------------------------------------------
        // IGNORE
        //----------------------------------------------------

        builder.Ignore(x => x.DomainEvents);
    }
}