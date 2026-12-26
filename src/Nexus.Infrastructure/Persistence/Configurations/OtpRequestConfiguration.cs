using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Identity;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class OtpRequestConfiguration : IEntityTypeConfiguration<OtpRequest>
{
    public void Configure(EntityTypeBuilder<OtpRequest> builder)
    {
        builder.ToTable("otp_requests", table =>
        {
            table.HasCheckConstraint("ck_otp_requests_phone_number_format", $"phone_number ~ '{PhoneNumberFormat.Pattern}'");
            table.HasCheckConstraint("ck_otp_requests_code_hash_length", "octet_length(code_hash) = 32");
            table.HasCheckConstraint("ck_otp_requests_attempt_count", "attempt_count >= 0");
            table.HasCheckConstraint("ck_otp_requests_expiry", "expires_at_utc > created_at_utc");
        });

        builder.HasKey(otp => otp.Id).HasName("pk_otp_requests");

        builder.Property(otp => otp.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(otp => otp.PhoneNumber).HasColumnName("phone_number").HasMaxLength(16).IsRequired();
        builder.Property(otp => otp.CodeHash).HasColumnName("code_hash").IsRequired();
        builder.Property(otp => otp.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(otp => otp.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(otp => otp.AttemptCount).HasColumnName("attempt_count");
        builder.Property(otp => otp.ConsumedAtUtc).HasColumnName("consumed_at_utc");

        // Rate limiting looks up recent requests per phone number; cleanup scans by expiry.
        builder.HasIndex(otp => new { otp.PhoneNumber, otp.CreatedAtUtc })
            .HasDatabaseName("ix_otp_requests_phone_number_created_at_utc");
        builder.HasIndex(otp => otp.ExpiresAtUtc).HasDatabaseName("ix_otp_requests_expires_at_utc");
    }
}
