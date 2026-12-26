using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Workspaces;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.ToTable("workspaces", table =>
            table.HasCheckConstraint("ck_workspaces_name_not_blank", "btrim(name) <> ''"));

        builder.HasKey(workspace => workspace.Id).HasName("pk_workspaces");

        builder.Property(workspace => workspace.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(workspace => workspace.Name).HasColumnName("name").HasMaxLength(Workspace.NameMaxLength).IsRequired();
        builder.Property(workspace => workspace.CreatedAtUtc).HasColumnName("created_at_utc");
    }
}
