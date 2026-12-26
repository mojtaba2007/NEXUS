using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Auditing;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(log => log.Id).HasName("pk_audit_logs");

        builder.Property(log => log.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(log => log.OccurredAtUtc).HasColumnName("occurred_at_utc");
        builder.Property(log => log.Action).HasColumnName("action").HasMaxLength(AuditLog.ActionMaxLength).IsRequired();
        builder.Property(log => log.CorrelationId).HasColumnName("correlation_id").HasMaxLength(AuditLog.CorrelationIdMaxLength).IsRequired();
        builder.Property(log => log.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(log => log.WorkspaceId).HasColumnName("workspace_id");
        builder.Property(log => log.EntityType).HasColumnName("entity_type").HasMaxLength(AuditLog.EntityTypeMaxLength);
        builder.Property(log => log.EntityId).HasColumnName("entity_id").HasMaxLength(AuditLog.EntityIdMaxLength);
        builder.Property(log => log.MetadataJson).HasColumnName("metadata").HasColumnType("jsonb");

        // No foreign keys on purpose: audit history must outlive deleted users and workspaces.
        builder.HasIndex(log => log.OccurredAtUtc).HasDatabaseName("ix_audit_logs_occurred_at_utc");
        builder.HasIndex(log => new { log.WorkspaceId, log.OccurredAtUtc })
            .HasDatabaseName("ix_audit_logs_workspace_id_occurred_at_utc");
    }
}
