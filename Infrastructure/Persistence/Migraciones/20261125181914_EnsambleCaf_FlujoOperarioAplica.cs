using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mix4_product_assembly_service.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class EnsambleCaf_FlujoOperarioAplica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "EstadoRevision",
                table: "Pro_EnsambleCaf",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.Sql("UPDATE Pro_EnsambleCaf SET EstadoRevision = 1 WHERE Estado = 1;");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCompletado",
                table: "Pro_EnsambleCaf",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioAplico",
                table: "Pro_EnsambleCaf",
                type: "varchar(36)",
                unicode: false,
                maxLength: 36,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioCompletado",
                table: "Pro_EnsambleCaf",
                type: "varchar(36)",
                unicode: false,
                maxLength: 36,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUsuarioMix4Aplico",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUsuarioMix4Completado",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "TipoMotivoRevision",
                table: "Pro_EnsambleCaf",
                type: "tinyint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pro_EnsambleCaf_Estado_EstadoRevision",
                table: "Pro_EnsambleCaf",
                columns: new[] { "Estado", "EstadoRevision" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pro_EnsambleCaf_Estado_EstadoRevision",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "EstadoRevision",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "FechaCompletado",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioAplico",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioCompletado",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioMix4Aplico",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioMix4Completado",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "TipoMotivoRevision",
                table: "Pro_EnsambleCaf");
        }
    }
}
