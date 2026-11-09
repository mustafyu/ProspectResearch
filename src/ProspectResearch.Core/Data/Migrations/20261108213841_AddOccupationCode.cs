using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <summary>
    /// E7e: each job ad's STYRK08 occupation code (TriggerEvent.OccupationCode), so office and sales jobs can be
    /// left out. Old job ads stay empty until "collect nav --from-scratch" fetches them again.
    /// </summary>
    public partial class AddOccupationCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OccupationCode",
                table: "TriggerEvents",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OccupationCode",
                table: "TriggerEvents");
        }
    }
}
