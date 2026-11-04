using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTriggerEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TriggerEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Source = table.Column<string>(type: "TEXT", nullable: false),
                    SourceId = table.Column<string>(type: "TEXT", nullable: false),
                    ContractorKey = table.Column<string>(type: "TEXT", nullable: false),
                    SourceUrl = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    PublishedOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Deadline = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    ValueNok = table.Column<decimal>(type: "TEXT", nullable: true),
                    BuyerName = table.Column<string>(type: "TEXT", nullable: false),
                    BuyerOrgNumber = table.Column<string>(type: "TEXT", nullable: true),
                    ContractorName = table.Column<string>(type: "TEXT", nullable: true),
                    ContractorOrgNumber = table.Column<string>(type: "TEXT", nullable: true),
                    CountyNumber = table.Column<string>(type: "TEXT", nullable: true),
                    MunicipalityNumber = table.Column<string>(type: "TEXT", nullable: true),
                    FirstSeenAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TriggerEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TriggerEvents_ContractorOrgNumber",
                table: "TriggerEvents",
                column: "ContractorOrgNumber");

            migrationBuilder.CreateIndex(
                name: "IX_TriggerEvents_PublishedOn",
                table: "TriggerEvents",
                column: "PublishedOn");

            migrationBuilder.CreateIndex(
                name: "IX_TriggerEvents_Source_SourceId_ContractorKey",
                table: "TriggerEvents",
                columns: new[] { "Source", "SourceId", "ContractorKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TriggerEvents");
        }
    }
}
