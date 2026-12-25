using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoTCU.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRecursos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Recursos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    RutaArchivo = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    TipoMime = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    EsPublico = table.Column<bool>(type: "bit", nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: true),
                    NivelAcademicoId = table.Column<int>(type: "int", nullable: true),
                    CompaniaId = table.Column<int>(type: "int", nullable: true),
                    PublicacionId = table.Column<int>(type: "int", nullable: true),
                    SubidoPorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaSubida = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recursos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recursos_AspNetUsers_SubidoPorId",
                        column: x => x.SubidoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Recursos_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Recursos_Companias_CompaniaId",
                        column: x => x.CompaniaId,
                        principalTable: "Companias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Recursos_NivelesAcademicos_NivelAcademicoId",
                        column: x => x.NivelAcademicoId,
                        principalTable: "NivelesAcademicos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Recursos_Publicaciones_PublicacionId",
                        column: x => x.PublicacionId,
                        principalTable: "Publicaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Descargas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecursoId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DireccionIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Descargas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Descargas_Recursos_RecursoId",
                        column: x => x.RecursoId,
                        principalTable: "Recursos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Descargas_RecursoId",
                table: "Descargas",
                column: "RecursoId");

            migrationBuilder.CreateIndex(
                name: "IX_Descargas_UsuarioId_Fecha",
                table: "Descargas",
                columns: new[] { "UsuarioId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_CategoriaId",
                table: "Recursos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_CompaniaId",
                table: "Recursos",
                column: "CompaniaId");

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_EsPublico",
                table: "Recursos",
                column: "EsPublico");

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_NivelAcademicoId",
                table: "Recursos",
                column: "NivelAcademicoId");

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_PublicacionId",
                table: "Recursos",
                column: "PublicacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Recursos_SubidoPorId",
                table: "Recursos",
                column: "SubidoPorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Descargas");

            migrationBuilder.DropTable(
                name: "Recursos");
        }
    }
}
