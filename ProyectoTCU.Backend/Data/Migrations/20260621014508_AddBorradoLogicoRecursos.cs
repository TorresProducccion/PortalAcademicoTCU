using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoTCU.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBorradoLogicoRecursos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EliminadoPorId",
                table: "Recursos",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEliminacion",
                table: "Recursos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_Activo",
                table: "Recursos",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_EliminadoPorId",
                table: "Recursos",
                column: "EliminadoPorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Recursos_AspNetUsers_EliminadoPorId",
                table: "Recursos",
                column: "EliminadoPorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Recursos_AspNetUsers_EliminadoPorId",
                table: "Recursos");

            migrationBuilder.DropIndex(
                name: "IX_Recursos_Activo",
                table: "Recursos");

            migrationBuilder.DropIndex(
                name: "IX_Recursos_EliminadoPorId",
                table: "Recursos");

            migrationBuilder.DropColumn(
                name: "EliminadoPorId",
                table: "Recursos");

            migrationBuilder.DropColumn(
                name: "FechaEliminacion",
                table: "Recursos");
        }
    }
}
