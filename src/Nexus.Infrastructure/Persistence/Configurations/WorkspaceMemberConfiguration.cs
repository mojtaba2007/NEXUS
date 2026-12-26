using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Identity;
using Nexus.Domain.Workspaces;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class WorkspaceMemberConfiguration : IEntityTypeConfiguration<WorkspaceMember>
{
    public void Configure(EntityTypeBuilder<WorkspaceMember> builder)
    {
        builder.ToTable("workspace_members", table =>
            table.HasCheckConstraint("ck_workspace_members_role", "role BETWEEN 1 AND 4"));

        builder.HasKey(member => new { member.WorkspaceId, member.UserId }).HasName("pk_workspace_members");

        builder.Property(member => member.WorkspaceId).HasColumnName("workspace_id");
        builder.Property(member => member.UserId).HasColumnName("user_id");
        builder.Property(member => member.Role).HasColumnName("role").HasConversion<short>();
        builder.Property(member => member.JoinedAtUtc).HasColumnName("joined_at_utc");

        // Deleting a workspace removes its memberships.
        builder.HasOne<Workspace>()
            .WithMany()
            .HasForeignKey(member => member.WorkspaceId)
            .HasConstraintName("fk_workspace_members_workspaces_workspace_id")
            .OnDelete(DeleteBehavior.Cascade);

        // A user who still belongs to a workspace cannot be deleted silently: the application must
        // transfer or close the workspace first (SRS section 8, account deletion).
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .HasConstraintName("fk_workspace_members_users_user_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(member => member.UserId).HasDatabaseName("ix_workspace_members_user_id");

        // At most one Owner per workspace (Owner = 1).
        builder.HasIndex(member => member.WorkspaceId)
            .IsUnique()
            .HasFilter("role = 1")
            .HasDatabaseName("ux_workspace_members_workspace_id_owner");
    }
}
