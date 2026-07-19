using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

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

        builder.Property(x => x.MentionedEmployeeId)
            .IsRequired();

        builder.Property(x => x.MentionedAt)
            .IsRequired();

        // ==========================
        // Message (1 - N)
        // ==========================

        builder.HasOne(x => x.Message)
            .WithMany(x => x.Mentions)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        // ==========================
        // Indexes
        // ==========================

        builder.HasIndex(x => x.MessageId);

        builder.HasIndex(x => x.MentionedEmployeeId);

        builder.HasIndex(x => new
        {
            x.MessageId,
            x.MentionedEmployeeId
        })
        .IsUnique();

        builder.HasIndex(x => x.MentionedAt);
    }
}