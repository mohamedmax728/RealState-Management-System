using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class checkpointupdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "file1",
                table: "checkpoints",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "file2",
                table: "checkpoints",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "file3",
                table: "checkpoints",
                type: "bytea",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "file1",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "file2",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "file3",
                table: "checkpoints");
        }
    }
}
