using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Nexus.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEntitlements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "feature_definitions",
                columns: table => new
                {
                    key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value_type = table.Column<short>(type: "smallint", nullable: false),
                    merge_mode = table.Column<short>(type: "smallint", nullable: false),
                    introduced_in_phase = table.Column<int>(type: "integer", nullable: false),
                    max_value = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_feature_definitions", x => x.key);
                    table.CheckConstraint("ck_feature_definitions_max_value", "max_value IS NULL OR max_value >= 0");
                    table.CheckConstraint("ck_feature_definitions_merge_mode", "merge_mode IN (1, 2, 3)");
                    table.CheckConstraint("ck_feature_definitions_value_type", "value_type IN (1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plans", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "entitlement_grants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    feature_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value = table.Column<long>(type: "bigint", nullable: false),
                    source = table.Column<short>(type: "smallint", nullable: false),
                    starts_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_entitlement_grants", x => x.id);
                    table.CheckConstraint("ck_entitlement_grants_period", "ends_at_utc IS NULL OR ends_at_utc > starts_at_utc");
                    table.CheckConstraint("ck_entitlement_grants_source", "source IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "fk_entitlement_grants_feature_definitions_feature_key",
                        column: x => x.feature_key,
                        principalTable: "feature_definitions",
                        principalColumn: "key",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_entitlement_grants_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usage_counters",
                columns: table => new
                {
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    feature_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    period_key = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    used = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usage_counters", x => new { x.workspace_id, x.feature_key, x.period_key });
                    table.CheckConstraint("ck_usage_counters_used", "used >= 0");
                    table.ForeignKey(
                        name: "fk_usage_counters_feature_definitions_feature_key",
                        column: x => x.feature_key,
                        principalTable: "feature_definitions",
                        principalColumn: "key",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_usage_counters_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "plan_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plan_versions", x => x.id);
                    table.CheckConstraint("ck_plan_versions_version_number", "version_number > 0");
                    table.ForeignKey(
                        name: "fk_plan_versions_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "plan_feature_values",
                columns: table => new
                {
                    plan_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    feature_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plan_feature_values", x => new { x.plan_version_id, x.feature_key });
                    table.ForeignKey(
                        name: "fk_plan_feature_values_feature_definitions_feature_key",
                        column: x => x.feature_key,
                        principalTable: "feature_definitions",
                        principalColumn: "key",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_plan_feature_values_plan_versions_plan_version_id",
                        column: x => x.plan_version_id,
                        principalTable: "plan_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    starts_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subscriptions", x => x.id);
                    table.CheckConstraint("ck_subscriptions_period", "ends_at_utc IS NULL OR ends_at_utc > starts_at_utc");
                    table.ForeignKey(
                        name: "fk_subscriptions_plan_versions_plan_version_id",
                        column: x => x.plan_version_id,
                        principalTable: "plan_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_subscriptions_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "feature_definitions",
                columns: new[] { "key", "introduced_in_phase", "max_value", "merge_mode", "value_type" },
                values: new object[,]
                {
                    { "bulk.operations", 3, null, (short)3, (short)1 },
                    { "channels.max", 3, 20L, (short)2, (short)2 },
                    { "delete.by_views", 3, null, (short)3, (short)1 },
                    { "delete.rules", 3, null, (short)3, (short)1 },
                    { "delete.scheduled", 3, null, (short)3, (short)1 },
                    { "drafts.max", 2, null, (short)2, (short)2 },
                    { "media.storage_mb", 2, null, (short)2, (short)2 },
                    { "publish.instant", 3, null, (short)3, (short)1 },
                    { "publish.priority_queue", 3, null, (short)3, (short)1 },
                    { "schedule.publications_per_month", 2, null, (short)2, (short)2 },
                    { "team.members.max", 0, null, (short)2, (short)2 }
                });

            migrationBuilder.InsertData(
                table: "plans",
                columns: new[] { "id", "code", "name" },
                values: new object[,]
                {
                    { new Guid("018f0000-0000-7000-8000-000000000001"), "free", "رایگان" },
                    { new Guid("018f0000-0000-7000-8000-000000000002"), "basic", "عادی" },
                    { new Guid("018f0000-0000-7000-8000-000000000003"), "pro", "پرو" },
                    { new Guid("018f0000-0000-7000-8000-000000000004"), "full", "کامل" }
                });

            migrationBuilder.InsertData(
                table: "plan_versions",
                columns: new[] { "id", "created_at_utc", "plan_id", "version_number" },
                values: new object[,]
                {
                    { new Guid("018f0000-0000-7000-8000-000000000101"), new DateTimeOffset(new DateTime(2026, 12, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("018f0000-0000-7000-8000-000000000001"), 1 },
                    { new Guid("018f0000-0000-7000-8000-000000000102"), new DateTimeOffset(new DateTime(2026, 12, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("018f0000-0000-7000-8000-000000000002"), 1 },
                    { new Guid("018f0000-0000-7000-8000-000000000103"), new DateTimeOffset(new DateTime(2026, 12, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("018f0000-0000-7000-8000-000000000003"), 1 },
                    { new Guid("018f0000-0000-7000-8000-000000000104"), new DateTimeOffset(new DateTime(2026, 12, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("018f0000-0000-7000-8000-000000000004"), 1 }
                });

            migrationBuilder.InsertData(
                table: "plan_feature_values",
                columns: new[] { "feature_key", "plan_version_id", "value" },
                values: new object[,]
                {
                    { "bulk.operations", new Guid("018f0000-0000-7000-8000-000000000101"), 0L },
                    { "channels.max", new Guid("018f0000-0000-7000-8000-000000000101"), 2L },
                    { "delete.by_views", new Guid("018f0000-0000-7000-8000-000000000101"), 0L },
                    { "delete.rules", new Guid("018f0000-0000-7000-8000-000000000101"), 0L },
                    { "delete.scheduled", new Guid("018f0000-0000-7000-8000-000000000101"), 0L },
                    { "drafts.max", new Guid("018f0000-0000-7000-8000-000000000101"), 20L },
                    { "media.storage_mb", new Guid("018f0000-0000-7000-8000-000000000101"), 200L },
                    { "publish.instant", new Guid("018f0000-0000-7000-8000-000000000101"), 1L },
                    { "publish.priority_queue", new Guid("018f0000-0000-7000-8000-000000000101"), 0L },
                    { "schedule.publications_per_month", new Guid("018f0000-0000-7000-8000-000000000101"), 10L },
                    { "team.members.max", new Guid("018f0000-0000-7000-8000-000000000101"), 1L },
                    { "bulk.operations", new Guid("018f0000-0000-7000-8000-000000000102"), 0L },
                    { "channels.max", new Guid("018f0000-0000-7000-8000-000000000102"), 2L },
                    { "delete.by_views", new Guid("018f0000-0000-7000-8000-000000000102"), 0L },
                    { "delete.rules", new Guid("018f0000-0000-7000-8000-000000000102"), 0L },
                    { "delete.scheduled", new Guid("018f0000-0000-7000-8000-000000000102"), 1L },
                    { "drafts.max", new Guid("018f0000-0000-7000-8000-000000000102"), 100L },
                    { "media.storage_mb", new Guid("018f0000-0000-7000-8000-000000000102"), 2048L },
                    { "publish.instant", new Guid("018f0000-0000-7000-8000-000000000102"), 1L },
                    { "publish.priority_queue", new Guid("018f0000-0000-7000-8000-000000000102"), 0L },
                    { "schedule.publications_per_month", new Guid("018f0000-0000-7000-8000-000000000102"), 100L },
                    { "team.members.max", new Guid("018f0000-0000-7000-8000-000000000102"), 2L },
                    { "bulk.operations", new Guid("018f0000-0000-7000-8000-000000000103"), 1L },
                    { "channels.max", new Guid("018f0000-0000-7000-8000-000000000103"), 8L },
                    { "delete.by_views", new Guid("018f0000-0000-7000-8000-000000000103"), 1L },
                    { "delete.rules", new Guid("018f0000-0000-7000-8000-000000000103"), 0L },
                    { "delete.scheduled", new Guid("018f0000-0000-7000-8000-000000000103"), 1L },
                    { "drafts.max", new Guid("018f0000-0000-7000-8000-000000000103"), 1000L },
                    { "media.storage_mb", new Guid("018f0000-0000-7000-8000-000000000103"), 10240L },
                    { "publish.instant", new Guid("018f0000-0000-7000-8000-000000000103"), 1L },
                    { "publish.priority_queue", new Guid("018f0000-0000-7000-8000-000000000103"), 0L },
                    { "schedule.publications_per_month", new Guid("018f0000-0000-7000-8000-000000000103"), 1000L },
                    { "team.members.max", new Guid("018f0000-0000-7000-8000-000000000103"), 5L },
                    { "bulk.operations", new Guid("018f0000-0000-7000-8000-000000000104"), 1L },
                    { "channels.max", new Guid("018f0000-0000-7000-8000-000000000104"), 16L },
                    { "delete.by_views", new Guid("018f0000-0000-7000-8000-000000000104"), 1L },
                    { "delete.rules", new Guid("018f0000-0000-7000-8000-000000000104"), 1L },
                    { "delete.scheduled", new Guid("018f0000-0000-7000-8000-000000000104"), 1L },
                    { "drafts.max", new Guid("018f0000-0000-7000-8000-000000000104"), -1L },
                    { "media.storage_mb", new Guid("018f0000-0000-7000-8000-000000000104"), 51200L },
                    { "publish.instant", new Guid("018f0000-0000-7000-8000-000000000104"), 1L },
                    { "publish.priority_queue", new Guid("018f0000-0000-7000-8000-000000000104"), 1L },
                    { "schedule.publications_per_month", new Guid("018f0000-0000-7000-8000-000000000104"), -1L },
                    { "team.members.max", new Guid("018f0000-0000-7000-8000-000000000104"), 20L }
                });

            migrationBuilder.CreateIndex(
                name: "IX_entitlement_grants_feature_key",
                table: "entitlement_grants",
                column: "feature_key");

            migrationBuilder.CreateIndex(
                name: "ix_entitlement_grants_workspace_id_feature_key",
                table: "entitlement_grants",
                columns: new[] { "workspace_id", "feature_key" });

            migrationBuilder.CreateIndex(
                name: "IX_plan_feature_values_feature_key",
                table: "plan_feature_values",
                column: "feature_key");

            migrationBuilder.CreateIndex(
                name: "ux_plan_versions_plan_id_version_number",
                table: "plan_versions",
                columns: new[] { "plan_id", "version_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_plans_code",
                table: "plans",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_plan_version_id",
                table: "subscriptions",
                column: "plan_version_id");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_workspace_id_starts_at_utc",
                table: "subscriptions",
                columns: new[] { "workspace_id", "starts_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_usage_counters_feature_key",
                table: "usage_counters",
                column: "feature_key");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "entitlement_grants");

            migrationBuilder.DropTable(
                name: "plan_feature_values");

            migrationBuilder.DropTable(
                name: "subscriptions");

            migrationBuilder.DropTable(
                name: "usage_counters");

            migrationBuilder.DropTable(
                name: "plan_versions");

            migrationBuilder.DropTable(
                name: "feature_definitions");

            migrationBuilder.DropTable(
                name: "plans");
        }
    }
}
