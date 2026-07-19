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

        builder.Property(x => x.UserId)
               .IsRequired();

        builder.Property(x => x.EntityType)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(x => x.EntityId)
               .IsRequired();

        builder.Property(x => x.Action)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(x => x.CorrelationId)
               .IsRequired();

        builder.Property(x => x.OldValues)
               .HasColumnType("jsonb");

        builder.Property(x => x.NewValues)
               .HasColumnType("jsonb");

        builder.Property(x => x.IpAddress)
               .HasMaxLength(45);

        builder.Property(x => x.UserAgent)
               .HasMaxLength(1000);

        builder.Property(x => x.CreatedAt)
               .HasPrecision(3)
               .IsRequired();

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.EntityType);

        builder.HasIndex(x => x.EntityId);

        builder.HasIndex(x => x.Action);

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => x.CorrelationId);

        builder.HasIndex(x => new
        {
            x.EntityType,
            x.EntityId
        });

        builder.HasIndex(x => new
        {
            x.UserId,
            x.CreatedAt
        });

        builder.HasIndex(x => new
        {
            x.CorrelationId,
            x.CreatedAt
        });

        //==================================================
        // DOMAIN EVENTS
        //==================================================

        builder.Ignore(x => x.DomainEvents);
    }
}