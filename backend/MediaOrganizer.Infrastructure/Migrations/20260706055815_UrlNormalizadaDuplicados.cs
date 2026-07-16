using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaOrganizer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UrlNormalizadaDuplicados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UrlNormalizada",
                table: "Items",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Items_UrlNormalizada",
                table: "Items",
                column: "UrlNormalizada",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Items_UrlNormalizada",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "UrlNormalizada",
                table: "Items");
        }
    }
}
