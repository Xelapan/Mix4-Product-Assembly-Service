using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mix4_product_assembly_service.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class EnsambleCaf_CrearTablasDocumento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Pro_EnsambleCaf",
                columns: table => new
                {
                    IdDocumento = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdBodega = table.Column<int>(type: "int", nullable: false),
                    IdDestino = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime", nullable: false),
                    IdUsuario = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    IdMotivo = table.Column<int>(type: "int", nullable: true),
                    Observaciones = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    IdEgreso = table.Column<int>(type: "int", nullable: true),
                    IdIngreso = table.Column<int>(type: "int", nullable: true),
                    IdEnsamble = table.Column<int>(type: "int", nullable: true),
                    IdRecepcion = table.Column<int>(type: "int", nullable: true),
                    IdEntrega = table.Column<int>(type: "int", nullable: true),
                    FechaAplicado = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pro_EnsambleCaf", x => x.IdDocumento);
                });

            migrationBuilder.CreateTable(
                name: "Pro_EnsambleCafDetalle",
                columns: table => new
                {
                    IdRenglon = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdDocumento = table.Column<int>(type: "int", nullable: false),
                    IdPlatillo = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,5)", nullable: false),
                    Firma = table.Column<string>(type: "varchar(400)", unicode: false, maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pro_EnsambleCafDetalle", x => x.IdRenglon);
                    table.CheckConstraint("CK_Pro_EnsambleCafDetalle_Cantidad", "Cantidad > 0");
                    table.ForeignKey(
                        name: "FK_Pro_EnsambleCafDetalle_Pro_EnsambleCaf_IdDocumento",
                        column: x => x.IdDocumento,
                        principalTable: "Pro_EnsambleCaf",
                        principalColumn: "IdDocumento",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Pro_EnsambleCafDetalleOpcion",
                columns: table => new
                {
                    IdOpcionTipo = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false),
                    IdArticulo = table.Column<int>(type: "int", nullable: false),
                    IdRenglon = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pro_EnsambleCafDetalleOpcion", x => new { x.IdRenglon, x.IdOpcionTipo, x.IdArticulo });
                    table.ForeignKey(
                        name: "FK_Pro_EnsambleCafDetalleOpcion_Pro_EnsambleCafDetalle_IdRenglon",
                        column: x => x.IdRenglon,
                        principalTable: "Pro_EnsambleCafDetalle",
                        principalColumn: "IdRenglon",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pro_EnsambleCafDetalle_IdDocumento",
                table: "Pro_EnsambleCafDetalle",
                column: "IdDocumento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pro_EnsambleCafDetalleOpcion");

            migrationBuilder.DropTable(
                name: "Pro_EnsambleCafDetalle");

            migrationBuilder.DropTable(
                name: "Pro_EnsambleCaf");
        }
    }
}
