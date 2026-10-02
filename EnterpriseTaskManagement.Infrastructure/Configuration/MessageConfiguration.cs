using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages");
 
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
 
        builder.Property(x => x.Content)
            .IsRequired()
            .HasMaxLength(Message.ContentMaxLength);
 
        builder.Property(x => x.MessageType)
            .HasConversion<int>()
            .IsRequired();
 
        builder.Property(x => x.SentAt).IsRequired();
 
        // Phân trang lịch sử: WHERE ConversationId = @id AND SentAt < @before ORDER BY SentAt DESC.
        // B-tree của PostgreSQL quét ngược được nên index tăng dần là đủ.
        builder.HasIndex(x => new { x.ConversationId, x.SentAt });
 
        // Chống trùng khi client retry. NULL không bị ràng buộc trong PostgreSQL.
        builder.HasIndex(x => new { x.ConversationId, x.SenderId, x.ClientMessageId })
            .IsUnique();
 
        // Message -> Conversation (không navigation). Không cascade: hệ thống chỉ xóa mềm.
        builder.HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);
 
        // Reply: tự tham chiếu, không navigation.
        builder.HasOne<Message>()
            .WithMany()
            .HasForeignKey(x => x.ReplyToMessageId)
            .OnDelete(DeleteBehavior.SetNull);
 
        // SenderId = User.Id. FK tới User (đổi tên entity cho đúng):
        // builder.HasOne<User>().WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
    }
}