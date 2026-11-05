using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.TaskManagement;

public sealed class TaskCommentConfiguration
    : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.ToTable("TaskComments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.TaskId)
            .IsRequired();

        builder.Property(x => x.EmployeeId)
            .IsRequired();

        builder.Property(x => x.Content)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.IsEdited)
            .HasDefaultValue(false);

        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(false);

        // Index để lấy comment theo Task
        builder.HasIndex(x => x.TaskId);

        builder.HasIndex(x => x.ParentCommentId);

        builder.HasOne(x => x.ParentComment)
            .WithMany(x => x.Replies)
            .HasForeignKey(x => x.ParentCommentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Index để lấy comment của Employee
        builder.HasIndex(x => x.EmployeeId);

        // Quan hệ TaskComment -> CommentMention
        builder.HasMany(x => x.Mentions)
            .WithOne(x => x.TaskComment)
            .HasForeignKey(x => x.TaskCommentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.User)
    .WithMany()
    .HasForeignKey(x => x.EmployeeId)
    .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Mentions)
            .HasField("_mentions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Quan hệ TaskComment -> TaskAttachment
        // KHÔNG map ở đây nếu Attachment chỉ thuộc Task.
    }
}