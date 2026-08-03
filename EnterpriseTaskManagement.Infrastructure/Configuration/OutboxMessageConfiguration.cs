using EnterpriseTaskManagement.Domain.Entities.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.Outbox;

public sealed class OutboxMessageConfiguration
    : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");


        builder.HasKey(x => x.Id);


        builder.Property(x => x.Id)
            .ValueGeneratedNever();



        builder.Property(x => x.AggregateId)
            .IsRequired();



        builder.Property(x => x.EventType)
            .IsRequired()
            .HasMaxLength(1000);



        builder.Property(x => x.EventData)
            .IsRequired()
            .HasColumnType("jsonb");



        builder.Property(x => x.OccurredOn)
            .IsRequired();



        builder.Property(x => x.ProcessedOn);



        builder.Property(x => x.RetryCount)
            .IsRequired()
            .HasDefaultValue(0);



        builder.Property(x => x.NextRetryAt);



        builder.Property(x => x.Error)
            .HasMaxLength(4000);



        // =====================================
        // Processing lock
        // =====================================


        builder.Property(x => x.Status)
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue("Pending");



        builder.Property(x => x.LockedBy)
            .HasMaxLength(100);



        builder.Property(x => x.LockedUntil);



        builder.Property(x => x.CorrelationId)
            .HasMaxLength(100);



        // =====================================
        // INDEXES
        // =====================================


        // Quan trọng nhất cho Background Worker
        //
        // SELECT *
        // FROM OutboxMessages
        // WHERE Status='Pending'
        // AND NextRetryAt <= NOW()
        // AND LockedUntil IS NULL
        //
        builder.HasIndex(x => new
        {
            x.Status,
            x.NextRetryAt,
            x.LockedUntil,
            x.OccurredOn
        });



        // Cleanup job
        // Xóa event cũ
        builder.HasIndex(x => x.ProcessedOn);



        // Retry
        builder.HasIndex(x => new
        {
            x.RetryCount,
            x.NextRetryAt
        });



        // Aggregate trace
        builder.HasIndex(x => x.AggregateId);



        // Distributed tracing
        builder.HasIndex(x => x.CorrelationId);



        // Event searching
        builder.HasIndex(x => x.EventType);
    }
}