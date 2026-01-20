using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class accupdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "verified",
                table: "accounts",
                newName: "verified_by_admin");

            migrationBuilder.RenameColumn(
                name: "proof",
                table: "accounts",
                newName: "payment_proof");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "verified_by_admin",
                table: "accounts",
                newName: "verified");

            migrationBuilder.RenameColumn(
                name: "payment_proof",
                table: "accounts",
                newName: "proof");
        }
    }
}
