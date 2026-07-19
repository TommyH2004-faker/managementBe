using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        //==================================================
        // TABLE
        //==================================================
        builder.ToTable("Users");

        //==================================================
        // PRIMARY KEY
        //==================================================
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        //==================================================
        // BASE ENTITY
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

        builder.Property(x => x.Version)
               .HasDefaultValue(0);

        builder.Property(x => x.RowVersion)
               .IsRowVersion()
               .IsConcurrencyToken();

        //==================================================
        // EMAIL VALUE OBJECT
        //==================================================

        builder.OwnsOne(x => x.Email, email =>
        {
            email.Property(e => e.Value)
                 .HasColumnName("Email")
                 .HasColumnType("varchar(255)")
                 .HasMaxLength(255)
                 .IsRequired();

            email.HasIndex(e => e.Value)
                 .IsUnique();
        });

        //==================================================
        // IDENTITY
        //==================================================

        builder.Property(x => x.PasswordHash)
               .HasMaxLength(500)
               .IsRequired();

        //==================================================
        // PERSONAL
        //==================================================

        builder.Property(x => x.FirstName)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(x => x.LastName)
               .HasMaxLength(100)
               .IsRequired();

        // Computed Property
        builder.Ignore(x => x.FullName);

        builder.Property(x => x.Gender)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        builder.Property(x => x.DateOfBirth);

        builder.Property(x => x.AvatarUrl)
               .HasMaxLength(500);

        builder.Property(x => x.PhoneNumber)
               .HasMaxLength(20);

        //==================================================
        // ACCOUNT
        //==================================================

        builder.Property(x => x.Status)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        builder.Property(x => x.EmailConfirmed)
               .HasDefaultValue(false);

        builder.Property(x => x.MustChangePassword)
               .HasDefaultValue(false);

        builder.Property(x => x.FailedLoginCount)
               .HasDefaultValue(0);

        builder.Property(x => x.LastLoginAt)
               .HasPrecision(3);

        builder.Property(x => x.LastPasswordChangedAt)
               .HasPrecision(3);

        builder.Property(x => x.LockoutEnd)
               .HasPrecision(3);

        //==================================================
        // INDEXES
        //==================================================

        builder.HasIndex("Email")
               .IsUnique();

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.PhoneNumber);

        builder.HasIndex(x => x.IsDeleted);

        builder.HasIndex(x => x.CreatedAt);

        //==================================================
        // RELATIONSHIPS
        //==================================================

        builder.HasMany(x => x.UserRoles)
               .WithOne(x => x.User)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.RefreshTokens)
               .WithOne(x => x.User)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // Login history nên giữ lại để audit
        builder.HasMany(x => x.LoginHistories)
               .WithOne(x => x.User)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.PasswordResetTokens)
               .WithOne(x => x.User)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.EmailInvitations)
               .WithOne(x => x.User)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        //==================================================
        // DOMAIN EVENTS
        //==================================================

        builder.Ignore(x => x.DomainEvents);

        //==================================================
        // GLOBAL QUERY FILTER
        //==================================================

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}