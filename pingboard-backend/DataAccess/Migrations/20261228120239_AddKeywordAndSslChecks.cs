using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddKeywordAndSslChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExpectedKeyword",
                table: "Monitors",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SslCheckedAt",
                table: "Monitors",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SslExpiresAt",
                table: "Monitors",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SslExpiryWarnDays",
                table: "Monitors",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExpectedKeyword",
                table: "Monitors");

            migrationBuilder.DropColumn(
                name: "SslCheckedAt",
                table: "Monitors");

            migrationBuilder.DropColumn(
                name: "SslExpiresAt",
                table: "Monitors");

            migrationBuilder.DropColumn(
                name: "SslExpiryWarnDays",
                table: "Monitors");
        }
    }
}
