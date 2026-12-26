using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexus.Domain.Auditing;
using Nexus.Domain.Entitlements;
using Nexus.Domain.Identity;
using Nexus.Domain.Workspaces;

namespace Nexus.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }

    DbSet<OtpRequest> OtpRequests { get; }

    DbSet<RefreshToken> RefreshTokens { get; }

    DbSet<Workspace> Workspaces { get; }

    DbSet<WorkspaceMember> WorkspaceMembers { get; }

    DbSet<AuditLog> AuditLogs { get; }

    DbSet<FeatureDefinition> FeatureDefinitions { get; }

    DbSet<Plan> Plans { get; }

    DbSet<PlanVersion> PlanVersions { get; }

    DbSet<PlanFeatureValue> PlanFeatureValues { get; }

    DbSet<Subscription> Subscriptions { get; }

    DbSet<EntitlementGrant> EntitlementGrants { get; }

    DbSet<UsageCounter> UsageCounters { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
