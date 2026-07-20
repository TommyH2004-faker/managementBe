using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration;

public sealed class ChecklistConfiguration
    : IEntityTypeConfiguration<Checklist>
{
    public void Configure(EntityTypeBuilder<Checklist> builder)
    {
        builder.ToTable("Checklists");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.IsCompleted)
            .HasDefaultValue(false);

        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(false);

        builder.HasIndex(x => x.TaskId);

        // Ánh xạ quan hệ Task -> Checklists
        builder.HasOne(x => x.Task)
            .WithMany("_checklists")
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

      // ChecklistConfiguration.cs

        // Ánh xạ quan hệ giữa Checklist và ChecklistItem
        builder.HasMany(x => x.Items)
            .WithOne(x => x.Checklist)
            .HasForeignKey(x => x.ChecklistId)
            .OnDelete(DeleteBehavior.Cascade);

        // Khai báo _items là backing field cho Items
        builder.Navigation(x => x.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
            }
}