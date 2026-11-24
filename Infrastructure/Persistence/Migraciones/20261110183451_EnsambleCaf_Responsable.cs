using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mix4_product_assembly_service.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class EnsambleCaf_Responsable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdMovimientoMotivo",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdResponsable",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdMovimientoMotivo",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdResponsable",
                table: "Pro_EnsambleCaf");
        }
    }
}
