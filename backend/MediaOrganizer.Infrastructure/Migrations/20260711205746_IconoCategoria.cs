using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaOrganizer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IconoCategoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Icono",
                table: "Categorias",
                type: "TEXT",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Icono",
                table: "Categorias");
        }
    }
}
