using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class ConversationMemberConfiguration : IEntityTypeConfiguration<ConversationMember>
{
    public void Configure(EntityTypeBuilder<ConversationMember> builder)
    {
        builder.ToTable("ConversationMembers");
 
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
 
        builder.Property(x => x.Role)
            .HasConversion<int>()
            .IsRequired();
 
        builder.Property(x => x.JoinedAt).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.IsMuted).IsRequired();
        builder.Property(x => x.IsPinned).IsRequired();
 
        // Một user chỉ có đúng một dòng trong một conversation (rời rồi vào lại = Rejoin, không insert mới).
        builder.HasIndex(x => new { x.ConversationId, x.UserId }).IsUnique();
 
        // "Các conversation của tôi": WHERE UserId = @me AND IsActive = true
        builder.HasIndex(x => new { x.UserId, x.IsActive });
 
        // UserId = User.Id = EmployeeProfile.UserId. Nên có FK tới bảng User để đảm bảo toàn vẹn
        // (đổi tên entity User cho đúng project):
        // builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        //
        // Không đặt navigation sang EmployeeProfile; khi đọc dữ liệu hiển thị hãy join:
        //   join e in db.EmployeeProfiles on m.UserId equals e.UserId
    }
}