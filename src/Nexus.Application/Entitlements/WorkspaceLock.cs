using Microsoft.EntityFrameworkCore;
using Nexus.Application.Abstractions;

namespace Nexus.Application.Entitlements;

/// <summary>
/// Takes a row lock on the workspace until the current transaction ends, so quota checks and the
/// writes that follow them cannot interleave (Architecture section 7). Call inside a transaction.
/// </summary>
internal static class WorkspaceLock
{
    public static Task AcquireAsync(IApplicationDbContext db, Guid workspaceId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM workspaces WHERE id = {workspaceId} FOR UPDATE",
            cancellationToken);
}
