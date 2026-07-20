using EnterpriseTaskManagement.Domain.Entities.FileManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.FileManagement;

public sealed class FileAttachmentConfiguration
    : IEntityTypeConfiguration<FileAttachment>
{
    public void Configure(
        EntityTypeBuilder<FileAttachment> builder)
    {
        builder.ToTable("FileAttachments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.FileId)
            .IsRequired();

        builder.Property(x => x.EntityType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.EntityId)
            .IsRequired();

        builder.Property(x => x.AttachedBy)
            .IsRequired();

        builder.Property(x => x.AttachedAt)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Một file thuộc StoredFile
        builder.HasOne<StoredFile>()
            .WithMany()
            .HasForeignKey(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tìm tất cả file của một entity
        builder.HasIndex(x => new
        {
            x.EntityType,
            x.EntityId
        });

        // Tìm tất cả attachment của một file
        builder.HasIndex(x => x.FileId);

        // Không cho đính kèm cùng 1 file vào cùng 1 entity nhiều lần
        builder.HasIndex(x => new
        {
            x.FileId,
            x.EntityType,
            x.EntityId
        }).IsUnique();

        builder.HasIndex(x => x.IsActive);
    }
}