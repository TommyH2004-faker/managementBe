using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations.Identity;

public sealed class NotificationSettingConfiguration
    : IEntityTypeConfiguration<NotificationSetting>
{
    public void Configure(EntityTypeBuilder<NotificationSetting> builder)
    {
        builder.ToTable("NotificationSettings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
               .ValueGeneratedNever();

        builder.Property(x => x.CreatedAt)
               .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
               .HasPrecision(3);

        builder.Property(x => x.DeletedAt)
               .HasPrecision(3);

        builder.Property(x => x.RowVersion)
               .IsRowVersion();

        builder.HasIndex(x => x.UserId)
               .IsUnique();

        builder.HasOne(x => x.User)
               .WithOne()
               .HasForeignKey<NotificationSetting>(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}