using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class initialAccount : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "unit_id",
                table: "accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounts_unit_id",
                table: "accounts",
                column: "unit_id");

            migrationBuilder.AddForeignKey(
                name: "fk_accounts_units_unit_id",
                table: "accounts",
                column: "unit_id",
                principalTable: "units",
                principalColumn: "unit_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_accounts_units_unit_id",
                table: "accounts");

            migrationBuilder.DropIndex(
                name: "ix_accounts_unit_id",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "unit_id",
                table: "accounts");
        }
    }
}
