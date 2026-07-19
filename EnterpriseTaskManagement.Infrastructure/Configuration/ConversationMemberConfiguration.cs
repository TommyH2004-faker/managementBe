using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class ConversationMemberConfiguration
    : IEntityTypeConfiguration<ConversationMember>
{
    public void Configure(EntityTypeBuilder<ConversationMember> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("ConversationMembers");

        //==================================================
        // PRIMARY KEY
        //==================================================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==================================================
        // PROPERTIES
        //==================================================

        builder.Property(x => x.ConversationId)
               .IsRequired();

        builder.Property(x => x.EmployeeId)
               .IsRequired();

        builder.Property(x => x.InvitedBy)
               .IsRequired();

        builder.Property(x => x.Role)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        builder.Property(x => x.JoinedAt)
               .IsRequired();

        builder.Property(x => x.LeftAt);

        builder.Property(x => x.LastReadAt);

        builder.Property(x => x.LastReadMessageId);

        builder.Property(x => x.IsMuted)
               .HasDefaultValue(false);

        builder.Property(x => x.IsPinned)
               .HasDefaultValue(false);

        builder.Property(x => x.IsActive)
               .HasDefaultValue(true);

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.ConversationId);

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.Role);

        builder.HasIndex(x => x.IsActive);

        builder.HasIndex(x => new
        {
            x.ConversationId,
            x.EmployeeId
        })
        .IsUnique();

        //==================================================
        // RELATIONSHIPS
        //==================================================

        builder.HasOne(x => x.Conversation)
               .WithMany(x => x.Members)
               .HasForeignKey(x => x.ConversationId)
               .OnDelete(DeleteBehavior.Cascade);

        // Nếu sau này EmployeeProfile có navigation:
        
        // builder.HasOne(x => x.Employee)
        //        .WithMany(x => x.Conversations)
        //        .HasForeignKey(x => x.EmployeeId)
        //        .OnDelete(DeleteBehavior.Restrict);

        //==================================================
        // DOMAIN EVENTS
        //==================================================

        builder.Ignore(x => x.DomainEvents);
    }
}