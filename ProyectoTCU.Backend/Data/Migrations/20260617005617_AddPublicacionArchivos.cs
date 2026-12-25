using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoTCU.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicacionArchivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PdfArchivo",
                table: "Publicaciones",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PdfNombreOriginal",
                table: "Publicaciones",
                type: "nvarchar(260)",
                maxLength: 260,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PortadaArchivo",
                table: "Publicaciones",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PdfArchivo",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "PdfNombreOriginal",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "PortadaArchivo",
                table: "Publicaciones");
        }
    }
}
