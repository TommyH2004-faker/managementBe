using EnterpriseTaskManagement.Domain.Entities.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Configuration.Organization;

public sealed class PositionConfiguration 
    : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable("Positions");


        // Primary Key
        builder.HasKey(x => x.Id);


        builder.Property(x => x.Id)
            .ValueGeneratedNever();



        // Code
        builder.Property(x => x.Code)
            .HasMaxLength(50)
            .IsRequired();


        builder.HasIndex(x => x.Code)
            .IsUnique();



        // Name
        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();



        // Description
        builder.Property(x => x.Description)
            .HasMaxLength(500)
            .HasDefaultValue(string.Empty);



  


        // Active
        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // DepartmentId (null = dùng chung toàn công ty)
        builder.Property(x => x.DepartmentId)
            .IsRequired(false);

        builder.HasOne(x => x.Department)
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.DepartmentId);



        /*
         * AggregateRoot kế thừa BaseEntity/AuditableEntity
         * nên các field:
         *
         * CreatedAt
         * UpdatedAt
         * CreatedBy
         * UpdatedBy
         * IsDeleted
         *
         * sẽ được map ở BaseEntity/AuditableEntity configuration
         * nếu bạn đã tạo.
         */


        // Index phục vụ query
        builder.HasIndex(x => x.IsActive);

    }
}