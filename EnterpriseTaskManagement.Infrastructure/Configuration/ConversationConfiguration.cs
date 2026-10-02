using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations");
 
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
 
        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Conversation.NameMaxLength);
 
        builder.Property(x => x.ConversationType)
            .HasConversion<int>()
            .IsRequired();
 
        builder.Property(x => x.DirectKey).HasMaxLength(80);
        builder.Property(x => x.Description).HasMaxLength(Conversation.DescriptionMaxLength);
        builder.Property(x => x.AvatarUrl).HasMaxLength(500);
        builder.Property(x => x.LastActivityAt).IsRequired();
        builder.Property(x => x.IsArchived).IsRequired();
 
        // Chống trùng Direct A-B/B-A. PostgreSQL coi NULL là khác nhau nên Group (DirectKey = null)
        // không bị ràng buộc, không cần filter.
        builder.HasIndex(x => x.DirectKey).IsUnique();
 
        builder.HasIndex(x => x.ProjectId);
        builder.HasIndex(x => x.DepartmentId);
        builder.HasIndex(x => x.LastActivityAt);
 
        // Các cột kế thừa từ AuditableEntity (CreatedAt/By, UpdatedAt/By, IsDeleted/DeletedAt/DeletedBy)
        // và AggregateRoot.Version do configuration chung của bạn xử lý; không cấu hình lại ở đây.
        // Nếu Version đang là concurrency token thì xem ghi chú ở tài liệu luồng nghiệp vụ (mục 6).
 
        // Members nằm trong aggregate
        builder.HasMany(x => x.Members)
            .WithOne()
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
 
        builder.Navigation(x => x.Members)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
 
        // LastMessageId: KHÔNG đặt FK (tránh vòng tham chiếu Conversation <-> Message).
        // ProjectId / DepartmentId: bỏ comment và đổi đúng tên entity của bạn để có FK.
        // builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        // builder.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}