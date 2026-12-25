using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoTCU.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBorradoLogicoPublicaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Eliminada",
                table: "Publicaciones",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EliminadaPorId",
                table: "Publicaciones",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEliminacion",
                table: "Publicaciones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Publicaciones_Eliminada",
                table: "Publicaciones",
                column: "Eliminada");

            migrationBuilder.CreateIndex(
                name: "IX_Publicaciones_EliminadaPorId",
                table: "Publicaciones",
                column: "EliminadaPorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Publicaciones_AspNetUsers_EliminadaPorId",
                table: "Publicaciones",
                column: "EliminadaPorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Publicaciones_AspNetUsers_EliminadaPorId",
                table: "Publicaciones");

            migrationBuilder.DropIndex(
                name: "IX_Publicaciones_Eliminada",
                table: "Publicaciones");

            migrationBuilder.DropIndex(
                name: "IX_Publicaciones_EliminadaPorId",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "Eliminada",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "EliminadaPorId",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "FechaEliminacion",
                table: "Publicaciones");
        }
    }
}
