using EnterpriseTaskManagement.Domain.Entities.Communication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Communication;

public sealed class ConversationConfiguration
    : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        //====================================================
        // TABLE
        //====================================================

        builder.ToTable("Conversations");

        //====================================================
        // PRIMARY KEY
        //====================================================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //====================================================
        // AUDIT
        //====================================================

        builder.Property(x => x.CreatedAt)
               .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.UpdatedBy);

        builder.Property(x => x.DeletedAt);

        builder.Property(x => x.DeletedBy);

        builder.Property(x => x.IsDeleted)
               .HasDefaultValue(false);

        builder.Property(x => x.RowVersion)
               .IsRowVersion()
               .IsConcurrencyToken();

        //====================================================
        // PROPERTIES
        //====================================================

        builder.Property(x => x.Name)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(x => x.Description)
               .HasMaxLength(500);

        builder.Property(x => x.AvatarUrl)
               .HasMaxLength(500);

        builder.Property(x => x.ConversationType)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        builder.Property(x => x.IsArchived)
               .HasDefaultValue(false);

        builder.Property(x => x.LastActivityAt)
               .IsRequired();

        builder.Property(x => x.ProjectId);

        builder.Property(x => x.DepartmentId);

        //====================================================
        // INDEXES
        //====================================================

        builder.HasIndex(x => x.ConversationType);

        builder.HasIndex(x => x.ProjectId);

        builder.HasIndex(x => x.DepartmentId);

        builder.HasIndex(x => x.LastActivityAt);

        builder.HasIndex(x => x.IsArchived);

        builder.HasIndex(x => x.IsDeleted);

        //====================================================
        // RELATIONSHIPS
        //====================================================

        builder.HasMany(x => x.Members)
               .WithOne(x => x.Conversation)
               .HasForeignKey(x => x.ConversationId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Messages)
               .WithOne(x => x.Conversation)
               .HasForeignKey(x => x.ConversationId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Drafts)
               .WithOne(x => x.Conversation)
               .HasForeignKey(x => x.ConversationId)
               .OnDelete(DeleteBehavior.Cascade);

        //====================================================
        // DOMAIN EVENTS
        //====================================================

        builder.Ignore(x => x.DomainEvents);

        //====================================================
        // QUERY FILTER
        //====================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}