using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Identity;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table => table.HasCheckConstraint(
            "ck_users_phone_number_format",
            $"phone_number ~ '{PhoneNumberFormat.Pattern}'"));

        builder.HasKey(user => user.Id).HasName("pk_users");

        builder.Property(user => user.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(user => user.PhoneNumber).HasColumnName("phone_number").HasMaxLength(16).IsRequired();
        builder.Property(user => user.CreatedAtUtc).HasColumnName("created_at_utc");

        builder.HasIndex(user => user.PhoneNumber).IsUnique().HasDatabaseName("ux_users_phone_number");
    }
}
