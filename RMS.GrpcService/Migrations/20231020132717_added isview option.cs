using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class addedisviewoption : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_viewed",
                table: "technicians",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_viewed",
                table: "technicians");
        }
    }
}
