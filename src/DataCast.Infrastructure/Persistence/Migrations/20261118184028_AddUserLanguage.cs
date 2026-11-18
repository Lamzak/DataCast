using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataCast.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "language",
                table: "users",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "sq");

            // Accounts from before this column get Albanian, the app's default; the default only fills them.
            migrationBuilder.Sql("ALTER TABLE users ALTER COLUMN language DROP DEFAULT;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "language",
                table: "users");
        }
    }
}
