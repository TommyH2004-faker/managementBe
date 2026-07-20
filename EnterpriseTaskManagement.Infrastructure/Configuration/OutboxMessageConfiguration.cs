using EnterpriseTaskManagement.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.Outbox;

public sealed class OutboxMessageConfiguration
    : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(
        EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.AggregateId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.EventType)
            .IsRequired()
            .HasMaxLength(500);

        // PostgreSQL
        builder.Property(x => x.EventData)
            .IsRequired()
            .HasColumnType("jsonb");

        // Nếu dùng SQL Server thì thay bằng:
        // builder.Property(x => x.EventData)
        //     .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.ProcessedAt);

        builder.Property(x => x.RetryCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.NextRetryAt);

        builder.Property(x => x.CorrelationId)
            .HasMaxLength(100);

        builder.Property(x => x.Error)
            .HasMaxLength(4000);

        // -------------------------
        // Indexes
        // -------------------------

        // Lấy các event chưa xử lý
        builder.HasIndex(x => x.ProcessedAt);

        // Sắp xếp theo thời gian tạo
        builder.HasIndex(x => x.CreatedAt);

        // Retry job
        builder.HasIndex(x => new
        {
            x.ProcessedAt,
            x.NextRetryAt
        });

        // Theo Aggregate
        builder.HasIndex(x => x.AggregateId);

        // Theo CorrelationId (trace request)
        builder.HasIndex(x => x.CorrelationId);

        // Theo loại Event
        builder.HasIndex(x => x.EventType);
    }
}