using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class MessageMentionConfiguration
    : IEntityTypeConfiguration<MessageMention>
{
    public void Configure(EntityTypeBuilder<MessageMention> builder)
    {
        builder.ToTable("MessageMentions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.MessageId)
            .IsRequired();

        builder.Property(x => x.MentionedUserId)
            .IsRequired();

        builder.Property(x => x.MentionedAt)
            .IsRequired();

        // Một user chỉ được mention 1 lần trong cùng một message.
        builder.HasIndex(x => new
        {
            x.MessageId,
            x.MentionedUserId
        })
        .IsUnique();

        // MessageMention -> Message
        builder.HasOne(x => x.Message)
            .WithMany(x => x.Mentions)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}