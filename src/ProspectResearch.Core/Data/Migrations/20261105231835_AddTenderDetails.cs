using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <summary>
    /// E7b: each tender's and contract's CPV codes, a short description and TED's framework flag, so the rules
    /// (Relevance/TenderRules) can tell the kind of work. Old rows stay empty until "collect --from-scratch".
    /// </summary>
    public partial class AddTenderDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CpvCodes",
                table: "TriggerEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "TriggerEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFrameworkAgreement",
                table: "TriggerEvents",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CpvCodes",
                table: "TriggerEvents");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "TriggerEvents");

            migrationBuilder.DropColumn(
                name: "IsFrameworkAgreement",
                table: "TriggerEvents");
        }
    }
}
