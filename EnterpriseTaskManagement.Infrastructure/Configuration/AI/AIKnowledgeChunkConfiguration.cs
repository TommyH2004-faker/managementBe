using EnterpriseTaskManagement.Domain.Entities.AI;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.AI;

public sealed class AIKnowledgeChunkConfiguration : IEntityTypeConfiguration<AIKnowledgeChunk>
{
    public void Configure(EntityTypeBuilder<AIKnowledgeChunk> builder)
    {
        builder.ToTable("AIKnowledgeChunks");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.SourceType)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.SourceId)
            .IsRequired();

        builder.Property(x => x.ChunkIndex)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.Content)
            .IsRequired();

        builder.Property(x => x.ContentHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.EmbeddingModel)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ProjectId);

        builder.Property(x => x.DepartmentId);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.Metadata)
            .HasColumnType("jsonb");

        builder.Property(x => x.SourceUpdatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        // Lưu trữ vector embedding dưới dạng mảng số thực real[]
        builder.Property<float[]>("Embedding")
            .HasColumnName("embedding")
            .HasColumnType("real[]");

        // Ràng buộc duy nhất: Mỗi phân đoạn của một bản ghi nguồn là duy nhất
        builder.HasIndex(x => new { x.SourceType, x.SourceId, x.ChunkIndex })
            .IsUnique();

        builder.HasIndex(x => new { x.SourceType, x.SourceId });
        builder.HasIndex(x => x.ProjectId);
        builder.HasIndex(x => x.DepartmentId);
        builder.HasIndex(x => x.IsActive);
    }
}
