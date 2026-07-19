using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class EmailInvitationConfiguration
    : IEntityTypeConfiguration<EmailInvitation>
{
    public void Configure(EntityTypeBuilder<EmailInvitation> builder)
    {
        //==================================================
        // TABLE
        //==================================================

        builder.ToTable("EmailInvitations");

        //==================================================
        // PRIMARY KEY
        //==================================================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==================================================
        // AUDIT
        //==================================================

        builder.Property(x => x.CreatedAt)
               .HasPrecision(3)
               .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt)
               .HasPrecision(3);

        builder.Property(x => x.UpdatedBy);

        builder.Property(x => x.DeletedAt)
               .HasPrecision(3);

        builder.Property(x => x.DeletedBy);

        builder.Property(x => x.IsDeleted)
               .HasDefaultValue(false);

        builder.Property(x => x.RowVersion)
               .IsRowVersion()
               .IsConcurrencyToken();

        //==================================================
        // PROPERTIES
        //==================================================

        builder.Property(x => x.Email)
               .HasMaxLength(255)
               .IsRequired();

        builder.Property(x => x.Token)
               .HasMaxLength(512)
               .IsRequired();

        builder.Property(x => x.ExpiresAt)
               .HasPrecision(3)
               .IsRequired();

        builder.Property(x => x.AcceptedAt)
               .HasPrecision(3);

        builder.Property(x => x.IsAccepted)
               .HasDefaultValue(false);

        // Computed Property
        builder.Ignore(x => x.IsExpired);

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => x.Email);

        builder.HasIndex(x => x.Token)
               .IsUnique();

        builder.HasIndex(x => x.ExpiresAt);

        builder.HasIndex(x => x.IsAccepted);

        builder.HasIndex(x => x.IsDeleted);

        //==================================================
        // RELATIONSHIP
        //==================================================

        builder.HasOne(x => x.User)
               .WithMany(x => x.EmailInvitations)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        //==================================================
        // GLOBAL QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}