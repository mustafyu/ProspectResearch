using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddJobAds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ParentOrgNumber",
                table: "Organisations",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SeenJobAds",
                columns: table => new
                {
                    Uuid = table.Column<string>(type: "TEXT", nullable: false),
                    FeedModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SeenAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeenJobAds", x => x.Uuid);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SeenJobAds_FeedModifiedAt",
                table: "SeenJobAds",
                column: "FeedModifiedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SeenJobAds");

            migrationBuilder.DropColumn(
                name: "ParentOrgNumber",
                table: "Organisations");
        }
    }
}
