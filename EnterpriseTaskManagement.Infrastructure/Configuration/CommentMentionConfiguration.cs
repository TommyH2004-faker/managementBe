using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class CommentMentionConfiguration
    : IEntityTypeConfiguration<CommentMention>
{
    public void Configure(EntityTypeBuilder<CommentMention> builder)
    {
        builder.ToTable("CommentMentions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.MentionedAt)
            .IsRequired();

        builder.Property(x => x.IsRead)
            .HasDefaultValue(false);

        builder.Property(x => x.ReadAt);

        builder.HasIndex(x => x.TaskCommentId);

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => new
        {
            x.TaskCommentId,
            x.EmployeeId
        }).IsUnique();

        builder.HasOne(x => x.TaskComment)
        .WithMany(x => x.Mentions)
        .HasForeignKey(x => x.TaskCommentId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}