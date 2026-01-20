using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class TechnicialDocumentAdded : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "technician_docs",
                columns: table => new
                {
                    technician_doc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    technician_id = table.Column<Guid>(type: "uuid", nullable: true),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    file_type = table.Column<string>(type: "text", nullable: true),
                    file_name = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_technician_docs", x => x.technician_doc_id);
                    table.ForeignKey(
                        name: "fk_technician_docs_technicians_technician_id",
                        column: x => x.technician_id,
                        principalTable: "technicians",
                        principalColumn: "technician_id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_technician_docs_technician_id",
                table: "technician_docs",
                column: "technician_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "technician_docs");
        }
    }
}
