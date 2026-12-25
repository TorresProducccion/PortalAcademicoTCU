using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoTCU.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConfiguracionInstitucional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Recursos_EsPublico",
                table: "Recursos");

            migrationBuilder.DropColumn(
                name: "EsPublico",
                table: "Recursos");

            migrationBuilder.CreateTable(
                name: "ConfiguracionesInstitucionales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Clave = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Valor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Grupo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Etiqueta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActualizadoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionesInstitucionales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConfiguracionesInstitucionales_AspNetUsers_ActualizadoPorId",
                        column: x => x.ActualizadoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionesInstitucionales_ActualizadoPorId",
                table: "ConfiguracionesInstitucionales",
                column: "ActualizadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionesInstitucionales_Clave",
                table: "ConfiguracionesInstitucionales",
                column: "Clave",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionesInstitucionales");

            migrationBuilder.AddColumn<bool>(
                name: "EsPublico",
                table: "Recursos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_EsPublico",
                table: "Recursos",
                column: "EsPublico");
        }
    }
}
