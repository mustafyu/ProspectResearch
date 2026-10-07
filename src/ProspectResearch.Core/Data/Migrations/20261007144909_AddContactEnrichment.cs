using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContactEnrichment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fixed by hand: EF guessed that CeoName was renamed to WebsiteSource, which is wrong.
            // CeoName became ContactName (so saved CEO names are kept), and WebsiteSource is new.
            migrationBuilder.RenameColumn(
                name: "CeoName",
                table: "Companies",
                newName: "ContactName");

            migrationBuilder.AddColumn<string>(
                name: "WebsiteSource",
                table: "Companies",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ContactInfoCheckedAt",
                table: "Companies",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactRole",
                table: "Companies",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "ContactRoleUpdated",
                table: "Companies",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Companies",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "EmailSource",
                table: "Companies",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactInfoCheckedAt",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "WebsiteSource",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "ContactRole",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "ContactRoleUpdated",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "EmailSource",
                table: "Companies");

            migrationBuilder.RenameColumn(
                name: "ContactName",
                table: "Companies",
                newName: "CeoName");
        }
    }
}
