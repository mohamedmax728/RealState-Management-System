using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class slotupdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "facility_id",
                table: "slots",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "slot_id",
                table: "facility_bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_slots_facility_id",
                table: "slots",
                column: "facility_id");

            migrationBuilder.CreateIndex(
                name: "ix_facility_bookings_slot_id",
                table: "facility_bookings",
                column: "slot_id");

            migrationBuilder.AddForeignKey(
                name: "fk_facility_bookings_slots_slot_id",
                table: "facility_bookings",
                column: "slot_id",
                principalTable: "slots",
                principalColumn: "slot_id");

            migrationBuilder.AddForeignKey(
                name: "fk_slots_facilitys_facility_id",
                table: "slots",
                column: "facility_id",
                principalTable: "facilitys",
                principalColumn: "facility_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_facility_bookings_slots_slot_id",
                table: "facility_bookings");

            migrationBuilder.DropForeignKey(
                name: "fk_slots_facilitys_facility_id",
                table: "slots");

            migrationBuilder.DropIndex(
                name: "ix_slots_facility_id",
                table: "slots");

            migrationBuilder.DropIndex(
                name: "ix_facility_bookings_slot_id",
                table: "facility_bookings");

            migrationBuilder.DropColumn(
                name: "facility_id",
                table: "slots");

            migrationBuilder.DropColumn(
                name: "slot_id",
                table: "facility_bookings");
        }
    }
}
