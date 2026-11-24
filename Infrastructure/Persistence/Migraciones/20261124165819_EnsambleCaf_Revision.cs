using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mix4_product_assembly_service.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class EnsambleCaf_Revision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AplicadoAutomatico",
                table: "Pro_EnsambleCaf",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEnvio",
                table: "Pro_EnsambleCaf",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaProximoIntento",
                table: "Pro_EnsambleCaf",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaRevision",
                table: "Pro_EnsambleCaf",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioEnvio",
                table: "Pro_EnsambleCaf",
                type: "varchar(36)",
                unicode: false,
                maxLength: 36,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUsuarioMix4Envio",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUsuarioMix4Revision",
                table: "Pro_EnsambleCaf",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioRevision",
                table: "Pro_EnsambleCaf",
                type: "varchar(36)",
                unicode: false,
                maxLength: 36,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoRechazo",
                table: "Pro_EnsambleCaf",
                type: "varchar(500)",
                unicode: false,
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pro_EnsambleCaf_Estado_FechaProximoIntento",
                table: "Pro_EnsambleCaf",
                columns: new[] { "Estado", "FechaProximoIntento" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pro_EnsambleCaf_Estado_FechaProximoIntento",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "AplicadoAutomatico",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "FechaEnvio",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "FechaProximoIntento",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "FechaRevision",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioEnvio",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioMix4Envio",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioMix4Revision",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "IdUsuarioRevision",
                table: "Pro_EnsambleCaf");

            migrationBuilder.DropColumn(
                name: "MotivoRechazo",
                table: "Pro_EnsambleCaf");
        }
    }
}
