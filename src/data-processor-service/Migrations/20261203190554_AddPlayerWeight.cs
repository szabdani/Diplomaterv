using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataProcessor.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerWeight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "weight_kg",
                schema: "dwh",
                table: "dim_player",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "weight_kg",
                schema: "dwh",
                table: "dim_player");
        }
    }
}
