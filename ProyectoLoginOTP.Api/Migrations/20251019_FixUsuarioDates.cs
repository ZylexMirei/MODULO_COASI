using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoLoginOTP.Api.Migrations
{
    public partial class FixUsuarioDates : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Rellenar NULLs existentes antes de cambiar el esquema
            migrationBuilder.Sql("UPDATE dbo.Usuarios SET FechaCreacion = GETDATE() WHERE FechaCreacion IS NULL");
            migrationBuilder.Sql("UPDATE dbo.Usuarios SET FechaActualizacion = GETDATE() WHERE FechaActualizacion IS NULL");

            // Hacer columnas nullable
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                table: "Usuarios",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaActualizacion",
                table: "Usuarios",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Volver a non-nullable usando un valor por defecto (seguro para rollback)
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaActualizacion",
                table: "Usuarios",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(2000, 1, 1),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                table: "Usuarios",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(2000, 1, 1),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);
        }
    }
}