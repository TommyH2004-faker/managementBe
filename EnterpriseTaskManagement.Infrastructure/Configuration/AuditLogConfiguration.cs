using EnterpriseTaskManagement.Domain.Entities.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Audit;

public sealed class AuditLogConfiguration
    : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("AuditLogs");

        //==================================================
        // PRIMARY KEY
        //==================================================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==================================================
        // PROPERTIES
        //==================================================

        // Người thực hiện
        builder.Property(x => x.UserId)
               .IsRequired();

        // Người bị tác động (nullable — chỉ có ở HRM / Security)
        builder.Property(x => x.AffectedUserId)
               .IsRequired(false);

        // Module nghiệp vụ: HRM | ProjectManagement | Security | …
        builder.Property(x => x.Module)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        // Loại entity bị tác động
        builder.Property(x => x.EntityType)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        // Id entity bị tác động
        builder.Property(x => x.EntityId)
               .IsRequired();

        // Hành động
        builder.Property(x => x.Action)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        // Mô tả human-readable
        builder.Property(x => x.Description)
               .HasMaxLength(1000)
               .IsRequired();

        // Giá trị cũ / mới (lưu JSON)
        builder.Property(x => x.OldValues)
               .HasColumnType("jsonb");

        builder.Property(x => x.NewValues)
               .HasColumnType("jsonb");

        // Địa chỉ IP (IPv4 tối đa 15, IPv6 tối đa 45)
        builder.Property(x => x.IpAddress)
               .HasMaxLength(45);

        // User-Agent
        builder.Property(x => x.UserAgent)
               .HasMaxLength(1000);

        // Correlation Id — gom nhiều log cùng 1 transaction
        builder.Property(x => x.CorrelationId)
               .IsRequired();

        // Thời gian tạo
        builder.Property(x => x.CreatedAt)
               .HasPrecision(3)
               .IsRequired();

        //==================================================
        // INDEXES
        //==================================================

        // Tra cứu theo người thực hiện
        builder.HasIndex(x => x.UserId);

        // Tra cứu theo người bị tác động (HRM queries)
        builder.HasIndex(x => x.AffectedUserId);

        // Tra cứu theo module nghiệp vụ
        builder.HasIndex(x => x.Module);

        // Tra cứu theo loại entity
        builder.HasIndex(x => x.EntityType);

        // Tra cứu theo entity cụ thể
        builder.HasIndex(x => x.EntityId);

        // Tra cứu theo hành động
        builder.HasIndex(x => x.Action);

        // Tra cứu theo thời gian
        builder.HasIndex(x => x.CreatedAt);

        // Gom các log cùng transaction
        builder.HasIndex(x => x.CorrelationId);

        // Composite: module + action (query dashboard)
        builder.HasIndex(x => new
        {
            x.Module,
            x.Action
        });

        // Composite: loại entity + id entity (xem lịch sử 1 record cụ thể)
        builder.HasIndex(x => new
        {
            x.EntityType,
            x.EntityId
        });

        // Composite: người thực hiện + thời gian (activity timeline)
        builder.HasIndex(x => new
        {
            x.UserId,
            x.CreatedAt
        });

        // Composite: module + thời gian (query báo cáo theo module)
        builder.HasIndex(x => new
        {
            x.Module,
            x.CreatedAt
        });

        // Composite: correlation id + thời gian
        builder.HasIndex(x => new
        {
            x.CorrelationId,
            x.CreatedAt
        });

        //==================================================
        // DOMAIN EVENTS (ignored — không persist vào DB)
        //==================================================

        builder.Ignore(x => x.DomainEvents);
    }
}