using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class MessageReactionConfiguration
    : IEntityTypeConfiguration<MessageReaction>
{
    public void Configure(EntityTypeBuilder<MessageReaction> builder)
    {
        builder.ToTable("MessageReactions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.MessageId)
            .IsRequired();

        // User.Id của người reaction.
        // Không tạo navigation/FK tới Identity User.
        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.ReactionType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.ReactedAt)
            .IsRequired();

        // Mỗi user chỉ có một reaction trên một message.
        builder.HasIndex(x => new
        {
            x.MessageId,
            x.UserId
        })
        .IsUnique();

        // MessageReaction -> Message
        builder.HasOne(x => x.Message)
            .WithMany(x => x.Reactions)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}