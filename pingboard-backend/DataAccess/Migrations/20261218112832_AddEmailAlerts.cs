using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AlertLogs_IncidentId",
                table: "AlertLogs");

            migrationBuilder.DropIndex(
                name: "IX_AlertChannels_WorkspaceId",
                table: "AlertChannels");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SentAt",
                table: "AlertLogs",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<int>(
                name: "Attempts",
                table: "AlertLogs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextAttemptAt",
                table: "AlertLogs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlertLogs_IncidentId_AlertChannelId_Event",
                table: "AlertLogs",
                columns: new[] { "IncidentId", "AlertChannelId", "Event" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlertLogs_NextAttemptAt",
                table: "AlertLogs",
                column: "NextAttemptAt",
                filter: "\"NextAttemptAt\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AlertChannels_WorkspaceId_Type_Target",
                table: "AlertChannels",
                columns: new[] { "WorkspaceId", "Type", "Target" },
                unique: true);

            // Workspaces created before alerts existed get their owner on the alert list, like new ones do.
            migrationBuilder.Sql("""
                INSERT INTO "AlertChannels" ("Id", "WorkspaceId", "Type", "Target", "IsActive")
                SELECT gen_random_uuid(), member."WorkspaceId", 'Email', "user"."Email", TRUE
                FROM "WorkspaceMembers" AS member
                JOIN "Users" AS "user" ON "user"."Id" = member."UserId"
                WHERE member."Role" = 'Owner'
                ON CONFLICT ("WorkspaceId", "Type", "Target") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AlertLogs_IncidentId_AlertChannelId_Event",
                table: "AlertLogs");

            migrationBuilder.DropIndex(
                name: "IX_AlertLogs_NextAttemptAt",
                table: "AlertLogs");

            migrationBuilder.DropIndex(
                name: "IX_AlertChannels_WorkspaceId_Type_Target",
                table: "AlertChannels");

            migrationBuilder.DropColumn(
                name: "Attempts",
                table: "AlertLogs");

            migrationBuilder.DropColumn(
                name: "NextAttemptAt",
                table: "AlertLogs");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SentAt",
                table: "AlertLogs",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlertLogs_IncidentId",
                table: "AlertLogs",
                column: "IncidentId");

            migrationBuilder.CreateIndex(
                name: "IX_AlertChannels_WorkspaceId",
                table: "AlertChannels",
                column: "WorkspaceId");
        }
    }
}
