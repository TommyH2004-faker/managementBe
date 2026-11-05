using EnterpriseTaskManagement.Domain.Entities.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Audit;

public sealed class ActivityLogConfiguration
    : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("ActivityLogs");

        //==================================================
        // PRIMARY KEY
        //==================================================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==================================================
        // PROPERTIES
        //==================================================

        builder.Property(x => x.EmployeeId)
    .IsRequired(false);

        builder.Property(x => x.ActivityType)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(x => x.EntityId)
               .IsRequired();

        builder.Property(x => x.CorrelationId)
               .IsRequired();

        builder.Property(x => x.Title)
               .HasMaxLength(200)
               .IsRequired();
       builder.Property(x => x.ActorUserId)
    .IsRequired();
        builder.Property(x => x.Description)
               .HasMaxLength(2000)
               .IsRequired();

        builder.Property(x => x.CreatedAt)
               .HasPrecision(3)
               .IsRequired();

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.EmployeeId);

        builder.HasIndex(x => x.ActivityType);

        builder.HasIndex(x => x.EntityId);

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => x.CorrelationId);

        builder.HasIndex(x => new
        {
            x.ActivityType,
            x.EntityId
        });

        builder.HasIndex(x => new
        {
            x.EmployeeId,
            x.CreatedAt
        });

        //==================================================
        // DOMAIN EVENTS
        //==================================================

        builder.Ignore(x => x.DomainEvents);
    }
}