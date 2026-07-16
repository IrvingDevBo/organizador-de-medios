using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaOrganizer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RutaParaEliminar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RutaParaEliminar",
                table: "Configuraciones",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RutaParaEliminar",
                table: "Configuraciones");
        }
    }
}
