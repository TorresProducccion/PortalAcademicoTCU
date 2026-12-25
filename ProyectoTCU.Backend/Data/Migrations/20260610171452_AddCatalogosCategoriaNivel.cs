using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoTCU.Backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogosCategoriaNivel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // NOTA: migración editada a mano. El orden importa:
            // 1) crear catálogos, 2) sembrarlos, 3) agregar FKs, 4) mapear los
            // valores de texto existentes por nombre, 5) eliminar las columnas de texto.

            migrationBuilder.AddColumn<int>(
                name: "CategoriaId",
                table: "Publicaciones",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NivelAcademicoId",
                table: "Publicaciones",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Categorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Icono = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Color = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GruposAcademicos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GruposAcademicos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NivelesAcademicos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrupoAcademicoId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NivelesAcademicos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NivelesAcademicos_GruposAcademicos_GrupoAcademicoId",
                        column: x => x.GrupoAcademicoId,
                        principalTable: "GruposAcademicos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Publicaciones_CategoriaId",
                table: "Publicaciones",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Publicaciones_NivelAcademicoId",
                table: "Publicaciones",
                column: "NivelAcademicoId");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Nombre",
                table: "Categorias",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GruposAcademicos_Nombre",
                table: "GruposAcademicos",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NivelesAcademicos_GrupoAcademicoId_Nombre",
                table: "NivelesAcademicos",
                columns: new[] { "GrupoAcademicoId", "Nombre" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Publicaciones_Categorias_CategoriaId",
                table: "Publicaciones",
                column: "CategoriaId",
                principalTable: "Categorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Publicaciones_NivelesAcademicos_NivelAcademicoId",
                table: "Publicaciones",
                column: "NivelAcademicoId",
                principalTable: "NivelesAcademicos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // --- Siembra de catálogos ---
            migrationBuilder.Sql("""
                INSERT INTO Categorias (Nombre, Icono, Color, Activa) VALUES
                  (N'Matemáticas', N'bi-calculator',     N'azul',  1),
                  (N'Ciencias',    N'bi-flask',          N'verde', 1),
                  (N'Lenguaje',    N'bi-book',           N'azul',  1),
                  (N'Inglés',      N'bi-translate',      N'verde', 1),
                  (N'TCU',         N'bi-heart-pulse',    N'azul',  1),
                  (N'Cursos',      N'bi-mortarboard',    N'verde', 1);

                INSERT INTO GruposAcademicos (Nombre, Orden) VALUES
                  (N'Primaria', 1), (N'Secundaria', 2), (N'Universidad', 3), (N'Idiomas', 4);

                INSERT INTO NivelesAcademicos (GrupoAcademicoId, Nombre, Orden, Activo)
                SELECT g.Id, n.Nombre, n.Orden, 1
                FROM (VALUES
                  (N'Primaria',    N'Primero',        1), (N'Primaria',    N'Segundo',       2),
                  (N'Primaria',    N'Tercero',        3), (N'Primaria',    N'Cuarto',        4),
                  (N'Primaria',    N'Quinto',         5), (N'Primaria',    N'Sexto',         6),
                  (N'Secundaria',  N'Sétimo',         1), (N'Secundaria',  N'Octavo',        2),
                  (N'Secundaria',  N'Noveno',         3), (N'Secundaria',  N'Décimo',        4),
                  (N'Secundaria',  N'Undécimo',       5),
                  (N'Universidad', N'Diplomado',      1), (N'Universidad', N'Bachillerato',  2),
                  (N'Universidad', N'Licenciatura',   3), (N'Universidad', N'Maestría',      4),
                  (N'Idiomas',     N'Inglés A0',      1), (N'Idiomas',     N'Inglés A1',     2),
                  (N'Idiomas',     N'Inglés A2',      3), (N'Idiomas',     N'Inglés B1',     4),
                  (N'Idiomas',     N'Inglés B2',      5), (N'Idiomas',     N'Inglés C1 / C2', 6)
                ) AS n (Grupo, Nombre, Orden)
                JOIN GruposAcademicos g ON g.Nombre = n.Grupo;
                """);

            // --- Mapear los valores de texto existentes a las nuevas FKs ---
            migrationBuilder.Sql("""
                UPDATE p SET p.CategoriaId = c.Id
                FROM Publicaciones p JOIN Categorias c ON c.Nombre = p.Categoria;

                UPDATE p SET p.NivelAcademicoId = n.Id
                FROM Publicaciones p JOIN NivelesAcademicos n ON n.Nombre = p.Nivel;
                """);

            // --- Eliminar las columnas de texto (ya mapeadas) ---
            migrationBuilder.DropColumn(
                name: "Categoria",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "Nivel",
                table: "Publicaciones");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Publicaciones_Categorias_CategoriaId",
                table: "Publicaciones");

            migrationBuilder.DropForeignKey(
                name: "FK_Publicaciones_NivelesAcademicos_NivelAcademicoId",
                table: "Publicaciones");

            migrationBuilder.DropTable(
                name: "Categorias");

            migrationBuilder.DropTable(
                name: "NivelesAcademicos");

            migrationBuilder.DropTable(
                name: "GruposAcademicos");

            migrationBuilder.DropIndex(
                name: "IX_Publicaciones_CategoriaId",
                table: "Publicaciones");

            migrationBuilder.DropIndex(
                name: "IX_Publicaciones_NivelAcademicoId",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "CategoriaId",
                table: "Publicaciones");

            migrationBuilder.DropColumn(
                name: "NivelAcademicoId",
                table: "Publicaciones");

            migrationBuilder.AddColumn<string>(
                name: "Categoria",
                table: "Publicaciones",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Nivel",
                table: "Publicaciones",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");
        }
    }
}
