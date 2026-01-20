using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class gurdcheckpoint : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "proof2",
                table: "guard_checkpoints",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "proof3",
                table: "guard_checkpoints",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "proof4",
                table: "guard_checkpoints",
                type: "bytea",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "proof2",
                table: "guard_checkpoints");

            migrationBuilder.DropColumn(
                name: "proof3",
                table: "guard_checkpoints");

            migrationBuilder.DropColumn(
                name: "proof4",
                table: "guard_checkpoints");
        }
    }
}
