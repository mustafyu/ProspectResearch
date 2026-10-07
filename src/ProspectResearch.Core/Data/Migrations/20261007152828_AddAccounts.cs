using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProspectResearch.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AccountsCheckedAt",
                table: "Companies",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccountsYear",
                table: "Companies",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PreviousRevenue",
                table: "Companies",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Profit",
                table: "Companies",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Revenue",
                table: "Companies",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccountsCheckedAt",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "AccountsYear",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "PreviousRevenue",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Profit",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Revenue",
                table: "Companies");
        }
    }
}
