using Nexus.Domain.Shared;

namespace Nexus.Domain.Auditing;

/// <summary>
/// Audit record for a sensitive operation. Must never contain secrets, tokens or OTP codes.
/// Workspace and actor ids are deliberately NOT foreign keys: audit history outlives deleted rows.
/// </summary>
public sealed class AuditLog
{
    public const int ActionMaxLength = 100;
    public const int EntityTypeMaxLength = 100;
    public const int EntityIdMaxLength = 100;
    public const int CorrelationIdMaxLength = 64;

    public AuditLog(
        Guid id,
        DateTimeOffset occurredAtUtc,
        string action,
        string correlationId,
        Guid? actorUserId = null,
        Guid? workspaceId = null,
        string? entityType = null,
        string? entityId = null,
        string? metadataJson = null)
    {
        Id = Ensure.NotEmpty(id);
        OccurredAtUtc = Ensure.Utc(occurredAtUtc);
        Action = Ensure.Text(action, ActionMaxLength);
        CorrelationId = Ensure.Text(correlationId, CorrelationIdMaxLength);
        ActorUserId = actorUserId;
        WorkspaceId = workspaceId;
        EntityType = entityType is null ? null : Ensure.Text(entityType, EntityTypeMaxLength);
        EntityId = entityId is null ? null : Ensure.Text(entityId, EntityIdMaxLength);
        MetadataJson = metadataJson;
    }

    public Guid Id { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public string Action { get; private set; }

    public string CorrelationId { get; private set; }

    public Guid? ActorUserId { get; private set; }

    public Guid? WorkspaceId { get; private set; }

    public string? EntityType { get; private set; }

    public string? EntityId { get; private set; }

    public string? MetadataJson { get; private set; }
}
