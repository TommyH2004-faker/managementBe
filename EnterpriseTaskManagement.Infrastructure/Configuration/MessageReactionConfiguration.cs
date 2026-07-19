using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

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

        builder.Property(x => x.EmployeeId)
            .IsRequired();

        builder.Property(x => x.ReactionType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.ReactedAt)
            .IsRequired();

        // ==========================
        // Message (1 - N)
        // ==========================

        builder.HasOne(x => x.Message)
            .WithMany(x => x.Reactions)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        // ==========================
        // Indexes
        // ==========================

        builder.HasIndex(x => x.MessageId);

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.ReactionType);

        builder.HasIndex(x => x.ReactedAt);

        builder.HasIndex(x => new
        {
            x.MessageId,
            x.EmployeeId
        })
        .IsUnique();
    }
}