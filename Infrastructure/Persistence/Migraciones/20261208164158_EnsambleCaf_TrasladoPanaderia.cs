using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mix4_product_assembly_service.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class EnsambleCaf_TrasladoPanaderia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdTrasladoEgreso",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdTrasladoIngreso",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdTrasladoEgreso",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdTrasladoIngreso",
                table: "Pro_EnsambleCaf");
        }
    }
}
