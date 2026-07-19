using EnterpriseTaskManagement.Domain.Entities.Kanban;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Kanban;

public sealed class KanbanBoardConfiguration
    : IEntityTypeConfiguration<KanbanBoard>
{
    public void Configure(EntityTypeBuilder<KanbanBoard> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("KanbanBoards");

        //==================================================
        // PRIMARY KEY
        //==================================================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==================================================
        // BASE ENTITY
        //==================================================

        builder.Property(x => x.CreatedAt)
               .HasPrecision(3)
               .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt)
               .HasPrecision(3);

        builder.Property(x => x.UpdatedBy);

        builder.Property(x => x.DeletedAt)
               .HasPrecision(3);

        builder.Property(x => x.DeletedBy);

        builder.Property(x => x.IsDeleted)
               .HasDefaultValue(false);

        builder.Property(x => x.RowVersion)
               .IsRowVersion()
               .IsConcurrencyToken();

        builder.Property(x => x.Version)
               .HasDefaultValue(0);

        //==================================================
        // PROPERTIES
        //==================================================

        builder.Property(x => x.ProjectId)
               .IsRequired();

        builder.Property(x => x.Name)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(x => x.Description)
               .HasMaxLength(1000);

        builder.Property(x => x.BoardType)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(x => x.IsDefault)
               .HasDefaultValue(false);

        builder.Property(x => x.IsActive)
               .HasDefaultValue(true);

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.ProjectId);

        builder.HasIndex(x => x.BoardType);

        builder.HasIndex(x => x.IsDefault);

        builder.HasIndex(x => x.IsActive);

        builder.HasIndex(x => x.IsDeleted);

        builder.HasIndex(x => new
        {
            x.ProjectId,
            x.Name
        })
        .IsUnique();

        //==================================================
        // RELATIONSHIPS
        //==================================================

        builder.HasOne(x => x.Project)
               .WithMany(x => x.KanbanBoards)
               .HasForeignKey(x => x.ProjectId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Columns)
               .WithOne(x => x.Board)
               .HasForeignKey(x => x.BoardId)
               .OnDelete(DeleteBehavior.Cascade);

        //==================================================
        // DOMAIN EVENTS
        //==================================================

        builder.Ignore(x => x.DomainEvents);

        //==================================================
        // QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}