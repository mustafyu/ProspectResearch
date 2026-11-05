using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <summary>
    /// E7a: the CollectorRuns table, when each collection step last started and ended (Collector/CollectorRun),
    /// shown on the search page.
    /// </summary>
    public partial class AddCollectorRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CollectorRuns",
                columns: table => new
                {
                    Step = table.Column<string>(type: "TEXT", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SucceededAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectorRuns", x => x.Step);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CollectorRuns");
        }
    }
}
