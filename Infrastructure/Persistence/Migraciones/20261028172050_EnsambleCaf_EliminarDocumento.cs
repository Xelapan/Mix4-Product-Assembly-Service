using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mix4_product_assembly_service.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class EnsambleCaf_EliminarDocumento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "Debaja",
                table: "Pro_EnsambleCaf",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUsuarioBajaMix4",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Debaja",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioBajaMix4",
                table: "Pro_EnsambleCaf");
        }
    }
}
