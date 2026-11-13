using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Kanban;

public sealed class KanbanColumnConfiguration : IEntityTypeConfiguration<KanbanColumn>
{
    public void Configure(EntityTypeBuilder<KanbanColumn> builder)
    {
        //==============================
        // TABLE
        //==============================
        builder.ToTable("KanbanColumns");

        //==============================
        // PRIMARY KEY
        //==============================
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==============================
        // PROPERTIES
        //==============================
        builder.Property(x => x.Name)
               .HasMaxLength(150)
               .IsRequired();

        builder.Property(x => x.ColumnType)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        builder.Property(x => x.OrderIndex)
               .IsRequired();

        builder.Property(x => x.WipLimit)
               .HasDefaultValue(0);

        builder.Property(x => x.Color)
               .HasMaxLength(20)
               .HasDefaultValue("#6c757d")
               .IsRequired();

        builder.Property(x => x.IsCompletedColumn)
               .HasDefaultValue(false);

        //==============================
        // INDEXES
        //==============================
        builder.HasIndex(x => x.BoardId);

        builder.HasIndex(x => new
        {
            x.BoardId,
            x.OrderIndex
        });

        builder.HasIndex(x => new
        {
            x.BoardId,
            x.Name
        }).IsUnique();

        //==============================
        // RELATIONSHIP
        //==============================
        builder.HasOne(x => x.Board)
               .WithMany(x => x.Columns)
               .HasForeignKey(x => x.BoardId)
               .OnDelete(DeleteBehavior.Cascade);

        // Nếu sau này thêm KanbanCard
        // builder.HasMany(x => x.Cards)
        //        .WithOne(x => x.Column)
        //        .HasForeignKey(x => x.ColumnId);

        //==============================
        // DOMAIN EVENTS
        //==============================
        builder.Ignore(x => x.DomainEvents);

        // Optimistic Concurrency Control bằng cột hệ thống xmin của PostgreSQL
        builder.Property<uint>("xmin")
            .IsRowVersion();
    }
}