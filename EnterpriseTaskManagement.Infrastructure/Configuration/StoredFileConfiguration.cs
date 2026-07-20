using EnterpriseTaskManagement.Domain.Entities.FileManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.FileManagement;

public sealed class StoredFileConfiguration
    : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("StoredFiles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.OriginalFileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.FileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Extension)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.MimeType)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Size)
            .IsRequired();

        builder.Property(x => x.StorageProvider)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.StoragePath)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.Checksum)
            .HasMaxLength(128);

        builder.Property(x => x.UploadedBy)
            .IsRequired();

        builder.Property(x => x.UploadedAt)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        // Audit (kế thừa AggregateRoot)
        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.UpdatedBy);

        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(x => x.DeletedAt);

        builder.Property(x => x.DeletedBy);

        // Index
        builder.HasIndex(x => x.FileName);

        builder.HasIndex(x => x.StoragePath)
            .IsUnique();

        builder.HasIndex(x => x.UploadedBy);

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.StorageProvider);

        builder.HasIndex(x => x.UploadedAt);

        // Global Query Filter (nếu bạn dùng Soft Delete)
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}