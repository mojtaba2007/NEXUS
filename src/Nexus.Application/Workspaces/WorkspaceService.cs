using Microsoft.EntityFrameworkCore;
using Nexus.Application.Abstractions;
using Nexus.Application.Entitlements;
using Nexus.Domain.Auditing;
using Nexus.Domain.Entitlements;
using Nexus.Domain.Identity;
using Nexus.Domain.Workspaces;

namespace Nexus.Application.Workspaces;

/// <summary>
/// Workspace and membership use cases. Every method first loads the caller's membership; a missing
/// membership is reported as NotFound so one workspace never reveals another's existence.
/// </summary>
public sealed class WorkspaceService(
    IApplicationDbContext db,
    EntitlementService entitlements,
    ICorrelationContext correlation,
    TimeProvider clock)
{
    public async Task<WorkspaceResult<WorkspaceSummary>> CreateAsync(
        Guid userId, string? name, CancellationToken cancellationToken)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > Workspace.NameMaxLength)
        {
            return WorkspaceResult<WorkspaceSummary>.Fail(WorkspaceError.InvalidName);
        }

        var now = clock.GetUtcNow();
        var workspace = new Workspace(Guid.CreateVersion7(), trimmed, now);
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, userId, WorkspaceRole.Owner, now));
        AddAudit("workspace.created", userId, workspace.Id, nameof(Workspace), workspace.Id.ToString(), now);

        // Every new workspace starts on the latest version of the free plan.
        var freePlanVersionId = await db.Plans
            .Where(plan => plan.Code == EntitlementCatalog.Free)
            .Join(db.PlanVersions, plan => plan.Id, version => version.PlanId, (plan, version) => new { version.Id, version.VersionNumber })
            .OrderByDescending(version => version.VersionNumber)
            .Select(version => version.Id)
            .FirstAsync(cancellationToken);
        db.Subscriptions.Add(new Subscription(Guid.CreateVersion7(), workspace.Id, freePlanVersionId, now));

        await db.SaveChangesAsync(cancellationToken);

        return WorkspaceResult<WorkspaceSummary>.Ok(
            new WorkspaceSummary(workspace.Id, workspace.Name, WorkspaceRole.Owner, now));
    }

    public async Task<IReadOnlyList<WorkspaceSummary>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.WorkspaceMembers
            .Where(member => member.UserId == userId)
            .Join(
                db.Workspaces,
                member => member.WorkspaceId,
                workspace => workspace.Id,
                (member, workspace) => new { workspace.Id, workspace.Name, member.Role, workspace.CreatedAtUtc })
            .OrderBy(row => row.Name)
            .Select(row => new WorkspaceSummary(row.Id, row.Name, row.Role, row.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<WorkspaceResult<WorkspaceSummary>> GetAsync(
        Guid userId, Guid workspaceId, CancellationToken cancellationToken)
    {
        var membership = await FindMembershipAsync(userId, workspaceId, cancellationToken);
        if (membership is null)
        {
            return WorkspaceResult<WorkspaceSummary>.Fail(WorkspaceError.NotFound);
        }

        var workspace = await db.Workspaces.FirstAsync(candidate => candidate.Id == workspaceId, cancellationToken);
        return WorkspaceResult<WorkspaceSummary>.Ok(
            new WorkspaceSummary(workspace.Id, workspace.Name, membership.Role, workspace.CreatedAtUtc));
    }

    public async Task<WorkspaceResult<IReadOnlyList<EntitlementItem>>> GetEntitlementsAsync(
        Guid userId, Guid workspaceId, CancellationToken cancellationToken)
    {
        if (await FindMembershipAsync(userId, workspaceId, cancellationToken) is null)
        {
            return WorkspaceResult<IReadOnlyList<EntitlementItem>>.Fail(WorkspaceError.NotFound);
        }

        return WorkspaceResult<IReadOnlyList<EntitlementItem>>.Ok(
            await entitlements.GetSnapshotAsync(workspaceId, cancellationToken));
    }

    public async Task<WorkspaceResult<IReadOnlyList<MemberSummary>>> ListMembersAsync(
        Guid userId, Guid workspaceId, CancellationToken cancellationToken)
    {
        var membership = await FindMembershipAsync(userId, workspaceId, cancellationToken);
        if (membership is null)
        {
            return WorkspaceResult<IReadOnlyList<MemberSummary>>.Fail(WorkspaceError.NotFound);
        }

        var showPhones = WorkspacePermissions.Has(membership.Role, WorkspaceAccess.ManageMembers);
        var rows = await db.WorkspaceMembers
            .Where(member => member.WorkspaceId == workspaceId)
            .Join(
                db.Users,
                member => member.UserId,
                user => user.Id,
                (member, user) => new { member.UserId, user.PhoneNumber, member.Role, member.JoinedAtUtc })
            .OrderBy(row => row.JoinedAtUtc)
            .ToListAsync(cancellationToken);

        IReadOnlyList<MemberSummary> members = rows
            .Select(row => new MemberSummary(row.UserId, showPhones ? row.PhoneNumber : null, row.Role, row.JoinedAtUtc))
            .ToList();
        return WorkspaceResult<IReadOnlyList<MemberSummary>>.Ok(members);
    }

    /// <summary>Adds an already-registered user (looked up by phone number) to the workspace.</summary>
    public async Task<WorkspaceResult<MemberSummary>> AddMemberAsync(
        Guid actorId, Guid workspaceId, string? phoneNumber, WorkspaceRole role, CancellationToken cancellationToken)
    {
        var actor = await FindMembershipAsync(actorId, workspaceId, cancellationToken);
        if (actor is null)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.NotFound);
        }

        if (!WorkspacePermissions.Has(actor.Role, WorkspaceAccess.ManageMembers))
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.Forbidden);
        }

        if (!Enum.IsDefined(role) || role == WorkspaceRole.Owner)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.InvalidRole);
        }

        if (!WorkspacePermissions.CanManage(actor.Role, role))
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.Forbidden);
        }

        if (!PhoneNumberNormalizer.TryNormalize(phoneNumber, out var phone))
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.InvalidPhone);
        }

        var user = await db.Users.FirstOrDefaultAsync(candidate => candidate.PhoneNumber == phone, cancellationToken);
        if (user is null)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.UserNotFound);
        }

        // The lock makes "count members, check the plan limit, insert" atomic per workspace.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await WorkspaceLock.AcquireAsync(db, workspaceId, cancellationToken);

        if (await FindMembershipAsync(user.Id, workspaceId, cancellationToken) is not null)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.AlreadyMember);
        }

        var memberCount = await db.WorkspaceMembers.CountAsync(member => member.WorkspaceId == workspaceId, cancellationToken);
        var decision = await entitlements.CheckLimitAsync(workspaceId, FeatureKeys.TeamMembersMax, memberCount, cancellationToken);
        if (!decision.Allowed)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.QuotaExceeded);
        }

        var now = clock.GetUtcNow();
        db.WorkspaceMembers.Add(new WorkspaceMember(workspaceId, user.Id, role, now));
        AddAudit("workspace.member_added", actorId, workspaceId, nameof(WorkspaceMember), user.Id.ToString(), now);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.AlreadyMember);
        }

        return WorkspaceResult<MemberSummary>.Ok(new MemberSummary(user.Id, phone, role, now));
    }

    public async Task<WorkspaceResult<MemberSummary>> ChangeRoleAsync(
        Guid actorId, Guid workspaceId, Guid targetUserId, WorkspaceRole newRole, CancellationToken cancellationToken)
    {
        var actor = await FindMembershipAsync(actorId, workspaceId, cancellationToken);
        if (actor is null)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.NotFound);
        }

        if (!WorkspacePermissions.Has(actor.Role, WorkspaceAccess.ManageMembers))
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.Forbidden);
        }

        if (!Enum.IsDefined(newRole) || newRole == WorkspaceRole.Owner)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.InvalidRole);
        }

        var target = await FindMembershipAsync(targetUserId, workspaceId, cancellationToken);
        if (target is null)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.NotFound);
        }

        if (target.Role == WorkspaceRole.Owner)
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.OwnerProtected);
        }

        if (!WorkspacePermissions.CanManage(actor.Role, target.Role) || !WorkspacePermissions.CanManage(actor.Role, newRole))
        {
            return WorkspaceResult<MemberSummary>.Fail(WorkspaceError.Forbidden);
        }

        target.ChangeRole(newRole);
        AddAudit("workspace.member_role_changed", actorId, workspaceId, nameof(WorkspaceMember), targetUserId.ToString(), clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);

        return WorkspaceResult<MemberSummary>.Ok(new MemberSummary(targetUserId, null, newRole, target.JoinedAtUtc));
    }

    /// <summary>Removes a member, or lets a non-owner member leave. Returns null on success.</summary>
    public async Task<WorkspaceError?> RemoveMemberAsync(
        Guid actorId, Guid workspaceId, Guid targetUserId, CancellationToken cancellationToken)
    {
        var actor = await FindMembershipAsync(actorId, workspaceId, cancellationToken);
        if (actor is null)
        {
            return WorkspaceError.NotFound;
        }

        var target = actorId == targetUserId
            ? actor
            : await FindMembershipAsync(targetUserId, workspaceId, cancellationToken);
        if (target is null)
        {
            return WorkspaceError.NotFound;
        }

        if (target.Role == WorkspaceRole.Owner)
        {
            return WorkspaceError.OwnerProtected;
        }

        var allowed = actorId == targetUserId
            || (WorkspacePermissions.Has(actor.Role, WorkspaceAccess.ManageMembers)
                && WorkspacePermissions.CanManage(actor.Role, target.Role));
        if (!allowed)
        {
            return WorkspaceError.Forbidden;
        }

        db.WorkspaceMembers.Remove(target);
        AddAudit("workspace.member_removed", actorId, workspaceId, nameof(WorkspaceMember), targetUserId.ToString(), clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    private Task<WorkspaceMember?> FindMembershipAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken) =>
        db.WorkspaceMembers.FirstOrDefaultAsync(
            member => member.WorkspaceId == workspaceId && member.UserId == userId,
            cancellationToken);

    private void AddAudit(string action, Guid actorId, Guid workspaceId, string entityType, string entityId, DateTimeOffset now) =>
        db.AuditLogs.Add(new AuditLog(
            Guid.CreateVersion7(),
            now,
            action,
            correlation.CorrelationId,
            actorId,
            workspaceId,
            entityType,
            entityId));
}
