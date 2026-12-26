using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Entitlements;
using Nexus.Domain.Workspaces;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class FeatureDefinitionConfiguration : IEntityTypeConfiguration<FeatureDefinition>
{
    public void Configure(EntityTypeBuilder<FeatureDefinition> builder)
    {
        builder.ToTable("feature_definitions", table =>
        {
            table.HasCheckConstraint("ck_feature_definitions_value_type", "value_type IN (1, 2)");
            table.HasCheckConstraint("ck_feature_definitions_merge_mode", "merge_mode IN (1, 2, 3)");
            table.HasCheckConstraint("ck_feature_definitions_max_value", "max_value IS NULL OR max_value >= 0");
        });

        builder.HasKey(definition => definition.Key).HasName("pk_feature_definitions");
        builder.Property(definition => definition.Key).HasColumnName("key").HasMaxLength(FeatureDefinition.KeyMaxLength).ValueGeneratedNever();
        builder.Property(definition => definition.ValueType).HasColumnName("value_type").HasConversion<short>();
        builder.Property(definition => definition.MergeMode).HasColumnName("merge_mode").HasConversion<short>();
        builder.Property(definition => definition.IntroducedInPhase).HasColumnName("introduced_in_phase");
        builder.Property(definition => definition.MaxValue).HasColumnName("max_value");

        builder.HasData(EntitlementCatalog.FeatureDefinitions);
    }
}

internal sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable("plans");
        builder.HasKey(plan => plan.Id).HasName("pk_plans");
        builder.Property(plan => plan.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(plan => plan.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
        builder.Property(plan => plan.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.HasIndex(plan => plan.Code).IsUnique().HasDatabaseName("ux_plans_code");

        builder.HasData(EntitlementCatalog.Plans);
    }
}

internal sealed class PlanVersionConfiguration : IEntityTypeConfiguration<PlanVersion>
{
    public void Configure(EntityTypeBuilder<PlanVersion> builder)
    {
        builder.ToTable("plan_versions", table =>
            table.HasCheckConstraint("ck_plan_versions_version_number", "version_number > 0"));
        builder.HasKey(version => version.Id).HasName("pk_plan_versions");
        builder.Property(version => version.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(version => version.PlanId).HasColumnName("plan_id");
        builder.Property(version => version.VersionNumber).HasColumnName("version_number");
        builder.Property(version => version.CreatedAtUtc).HasColumnName("created_at_utc");

        builder.HasOne<Plan>()
            .WithMany()
            .HasForeignKey(version => version.PlanId)
            .HasConstraintName("fk_plan_versions_plans_plan_id")
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(version => new { version.PlanId, version.VersionNumber })
            .IsUnique()
            .HasDatabaseName("ux_plan_versions_plan_id_version_number");

        builder.HasData(EntitlementCatalog.PlanVersions);
    }
}

internal sealed class PlanFeatureValueConfiguration : IEntityTypeConfiguration<PlanFeatureValue>
{
    public void Configure(EntityTypeBuilder<PlanFeatureValue> builder)
    {
        builder.ToTable("plan_feature_values");
        builder.HasKey(value => new { value.PlanVersionId, value.FeatureKey }).HasName("pk_plan_feature_values");
        builder.Property(value => value.PlanVersionId).HasColumnName("plan_version_id");
        builder.Property(value => value.FeatureKey).HasColumnName("feature_key").HasMaxLength(FeatureDefinition.KeyMaxLength);
        builder.Property(value => value.Value).HasColumnName("value");

        builder.HasOne<PlanVersion>()
            .WithMany()
            .HasForeignKey(value => value.PlanVersionId)
            .HasConstraintName("fk_plan_feature_values_plan_versions_plan_version_id")
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeatureDefinition>()
            .WithMany()
            .HasForeignKey(value => value.FeatureKey)
            .HasConstraintName("fk_plan_feature_values_feature_definitions_feature_key")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(EntitlementCatalog.PlanValues);
    }
}

internal sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions", table =>
            table.HasCheckConstraint("ck_subscriptions_period", "ends_at_utc IS NULL OR ends_at_utc > starts_at_utc"));
        builder.HasKey(subscription => subscription.Id).HasName("pk_subscriptions");
        builder.Property(subscription => subscription.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(subscription => subscription.WorkspaceId).HasColumnName("workspace_id");
        builder.Property(subscription => subscription.PlanVersionId).HasColumnName("plan_version_id");
        builder.Property(subscription => subscription.StartsAtUtc).HasColumnName("starts_at_utc");
        builder.Property(subscription => subscription.EndsAtUtc).HasColumnName("ends_at_utc");

        builder.HasOne<Workspace>()
            .WithMany()
            .HasForeignKey(subscription => subscription.WorkspaceId)
            .HasConstraintName("fk_subscriptions_workspaces_workspace_id")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<PlanVersion>()
            .WithMany()
            .HasForeignKey(subscription => subscription.PlanVersionId)
            .HasConstraintName("fk_subscriptions_plan_versions_plan_version_id")
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(subscription => new { subscription.WorkspaceId, subscription.StartsAtUtc })
            .HasDatabaseName("ix_subscriptions_workspace_id_starts_at_utc");
    }
}

internal sealed class EntitlementGrantConfiguration : IEntityTypeConfiguration<EntitlementGrant>
{
    public void Configure(EntityTypeBuilder<EntitlementGrant> builder)
    {
        builder.ToTable("entitlement_grants", table =>
        {
            table.HasCheckConstraint("ck_entitlement_grants_source", "source IN (1, 2, 3)");
            table.HasCheckConstraint("ck_entitlement_grants_period", "ends_at_utc IS NULL OR ends_at_utc > starts_at_utc");
        });
        builder.HasKey(grant => grant.Id).HasName("pk_entitlement_grants");
        builder.Property(grant => grant.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(grant => grant.WorkspaceId).HasColumnName("workspace_id");
        builder.Property(grant => grant.FeatureKey).HasColumnName("feature_key").HasMaxLength(FeatureDefinition.KeyMaxLength);
        builder.Property(grant => grant.Value).HasColumnName("value");
        builder.Property(grant => grant.Source).HasColumnName("source").HasConversion<short>();
        builder.Property(grant => grant.StartsAtUtc).HasColumnName("starts_at_utc");
        builder.Property(grant => grant.EndsAtUtc).HasColumnName("ends_at_utc");
        builder.Property(grant => grant.Note).HasColumnName("note").HasMaxLength(EntitlementGrant.NoteMaxLength);

        builder.HasOne<Workspace>()
            .WithMany()
            .HasForeignKey(grant => grant.WorkspaceId)
            .HasConstraintName("fk_entitlement_grants_workspaces_workspace_id")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<FeatureDefinition>()
            .WithMany()
            .HasForeignKey(grant => grant.FeatureKey)
            .HasConstraintName("fk_entitlement_grants_feature_definitions_feature_key")
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(grant => new { grant.WorkspaceId, grant.FeatureKey })
            .HasDatabaseName("ix_entitlement_grants_workspace_id_feature_key");
    }
}

internal sealed class UsageCounterConfiguration : IEntityTypeConfiguration<UsageCounter>
{
    public void Configure(EntityTypeBuilder<UsageCounter> builder)
    {
        builder.ToTable("usage_counters", table =>
            table.HasCheckConstraint("ck_usage_counters_used", "used >= 0"));
        builder.HasKey(counter => new { counter.WorkspaceId, counter.FeatureKey, counter.PeriodKey }).HasName("pk_usage_counters");
        builder.Property(counter => counter.WorkspaceId).HasColumnName("workspace_id");
        builder.Property(counter => counter.FeatureKey).HasColumnName("feature_key").HasMaxLength(FeatureDefinition.KeyMaxLength);
        builder.Property(counter => counter.PeriodKey).HasColumnName("period_key").HasMaxLength(UsageCounter.PeriodKeyMaxLength);
        builder.Property(counter => counter.Used).HasColumnName("used");

        builder.HasOne<Workspace>()
            .WithMany()
            .HasForeignKey(counter => counter.WorkspaceId)
            .HasConstraintName("fk_usage_counters_workspaces_workspace_id")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<FeatureDefinition>()
            .WithMany()
            .HasForeignKey(counter => counter.FeatureKey)
            .HasConstraintName("fk_usage_counters_feature_definitions_feature_key")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
