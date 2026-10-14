using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataCast.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DatasetFileFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "decimal_separator",
                table: "datasets");

            migrationBuilder.DropColumn(
                name: "delimiter",
                table: "datasets");

            migrationBuilder.AddColumn<string>(
                name: "format",
                table: "datasets",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "format",
                table: "datasets");

            migrationBuilder.AddColumn<string>(
                name: "decimal_separator",
                table: "datasets",
                type: "character varying(1)",
                maxLength: 1,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "delimiter",
                table: "datasets",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);
        }
    }
}
