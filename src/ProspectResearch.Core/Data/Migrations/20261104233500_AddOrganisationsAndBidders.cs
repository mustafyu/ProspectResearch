using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganisationsAndBidders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Organisations",
                columns: table => new
                {
                    OrgNumber = table.Column<string>(type: "TEXT", nullable: false),
                    Found = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsSubUnit = table.Column<bool>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: true),
                    OrganisationForm = table.Column<string>(type: "TEXT", nullable: true),
                    IndustryCode = table.Column<string>(type: "TEXT", nullable: true),
                    MunicipalityNumber = table.Column<string>(type: "TEXT", nullable: true),
                    MunicipalityName = table.Column<string>(type: "TEXT", nullable: true),
                    CountyNumber = table.Column<string>(type: "TEXT", nullable: true),
                    EmployeeCount = table.Column<int>(type: "INTEGER", nullable: true),
                    IsBankrupt = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsBeingWoundUp = table.Column<bool>(type: "INTEGER", nullable: false),
                    SubUnitCounties = table.Column<string>(type: "TEXT", nullable: false),
                    FetchedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organisations", x => x.OrgNumber);
                });

            migrationBuilder.CreateTable(
                name: "TenderBidders",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Source = table.Column<string>(type: "TEXT", nullable: false),
                    SourceId = table.Column<string>(type: "TEXT", nullable: false),
                    OrgNumber = table.Column<string>(type: "TEXT", nullable: true),
                    Name = table.Column<string>(type: "TEXT", nullable: true),
                    Won = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenderBidders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TenderBidders_OrgNumber",
                table: "TenderBidders",
                column: "OrgNumber");

            migrationBuilder.CreateIndex(
                name: "IX_TenderBidders_Source_SourceId",
                table: "TenderBidders",
                columns: new[] { "Source", "SourceId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Organisations");

            migrationBuilder.DropTable(
                name: "TenderBidders");
        }
    }
}
