using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        //----------------------------------------------------
        // TABLE
        //----------------------------------------------------
        builder.ToTable("Users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        //----------------------------------------------------
        // BASE
        //----------------------------------------------------

        builder.Property(x => x.CreatedAt)
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .HasPrecision(3);

        builder.Property(x => x.DeletedAt)
            .HasPrecision(3);

        builder.Property(x => x.Version)
            .HasDefaultValue(0);

        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(false);

        //----------------------------------------------------
        // EMAIL VALUE OBJECT
        //----------------------------------------------------

        builder.OwnsOne(x => x.Email, email =>
        {
            email.Property(x => x.Value)
                .HasColumnName("Email")
                .HasMaxLength(255)
                .HasColumnType("varchar(255)")
                .IsRequired();

            email.HasIndex(x => x.Value)
                 .IsUnique();
        });

        //----------------------------------------------------
        // USERNAME VALUE OBJECT
        //----------------------------------------------------

        builder.OwnsOne(x => x.Username, username =>
        {
            username.Property(x => x.Value)
                .HasColumnName("Username")
                .HasMaxLength(30)
                .HasColumnType("varchar(30)")
                .IsRequired();
        });

        //----------------------------------------------------
        // PASSWORD VALUE OBJECT
        //----------------------------------------------------

        builder.OwnsOne(x => x.PasswordHash, password =>
       {
       password.Property(p => p.Hash)
              .HasColumnName("PasswordHash")
              .HasMaxLength(500)
              .IsRequired();

       password.Property(p => p.Algorithm)
              .HasColumnName("PasswordAlgorithm")
              .HasMaxLength(30)
              .IsRequired();

       password.Property(p => p.ChangedAt)
              .HasColumnName("PasswordChangedAt")
              .HasPrecision(3)
              .IsRequired();

       password.Property(p => p.MustChangePassword)
              .HasColumnName("PasswordMustChange")
              .HasDefaultValue(false);
       });

        //----------------------------------------------------
        // PERSONAL
        //----------------------------------------------------

        builder.Property(x => x.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Ignore(x => x.FullName);

        builder.Property(x => x.Gender)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.DateOfBirth);

        builder.Property(x => x.AvatarUrl)
            .HasMaxLength(500);

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(20);

        //----------------------------------------------------
        // ACCOUNT
        //----------------------------------------------------

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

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

        //----------------------------------------------------
        // INDEX
        //----------------------------------------------------

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.PhoneNumber);

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => x.IsDeleted);

        //----------------------------------------------------
        // RELATIONSHIP
        //----------------------------------------------------

        builder.HasMany(x => x.UserRoles)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId);

        builder.HasMany(x => x.RefreshTokens)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId);

        builder.HasMany(x => x.LoginHistories)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.PasswordResetTokens)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId);

        builder.HasMany(x => x.EmailInvitations)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId);

        //----------------------------------------------------
        // DOMAIN EVENT
        //----------------------------------------------------

        builder.Ignore(x => x.DomainEvents);

        //----------------------------------------------------
        // QUERY FILTER
        //----------------------------------------------------

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}