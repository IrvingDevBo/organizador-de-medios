using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaOrganizer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DescripcionEtiquetasYConversionLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Descripcion",
                table: "Items",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescripcionNormalizada",
                table: "Items",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreNormalizado",
                table: "Items",
                type: "TEXT",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UrlOrigen",
                table: "Items",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CamposCategoria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CategoriaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CamposCategoria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CamposCategoria_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Etiquetas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Display = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Etiquetas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ItemValoresCampo",
                columns: table => new
                {
                    ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    CampoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Valor = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemValoresCampo", x => new { x.ItemId, x.CampoId });
                    table.ForeignKey(
                        name: "FK_ItemValoresCampo_CamposCategoria_CampoId",
                        column: x => x.CampoId,
                        principalTable: "CamposCategoria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ItemValoresCampo_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ItemEtiquetas",
                columns: table => new
                {
                    ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    EtiquetaId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemEtiquetas", x => new { x.ItemId, x.EtiquetaId });
                    table.ForeignKey(
                        name: "FK_ItemEtiquetas_Etiquetas_EtiquetaId",
                        column: x => x.EtiquetaId,
                        principalTable: "Etiquetas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ItemEtiquetas_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Items_NombreNormalizado",
                table: "Items",
                column: "NombreNormalizado");

            migrationBuilder.CreateIndex(
                name: "IX_CamposCategoria_CategoriaId",
                table: "CamposCategoria",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Etiquetas_Nombre",
                table: "Etiquetas",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemEtiquetas_EtiquetaId",
                table: "ItemEtiquetas",
                column: "EtiquetaId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemValoresCampo_CampoId",
                table: "ItemValoresCampo",
                column: "CampoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ItemEtiquetas");

            migrationBuilder.DropTable(
                name: "ItemValoresCampo");

            migrationBuilder.DropTable(
                name: "Etiquetas");

            migrationBuilder.DropTable(
                name: "CamposCategoria");

            migrationBuilder.DropIndex(
                name: "IX_Items_NombreNormalizado",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "Descripcion",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "DescripcionNormalizada",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "NombreNormalizado",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "UrlOrigen",
                table: "Items");
        }
    }
}
