using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrbitNet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChapterPlanet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Varsayılan yalnızca mevcut satırlar için geçicidir; gerçek değeri seeder yazar.
            migrationBuilder.AddColumn<JsonElement>(
                name: "planet",
                table: "chapters",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{\"seed\": 0, \"palette\": \"verdant\"}'::jsonb");
            migrationBuilder.Sql("ALTER TABLE chapters ALTER COLUMN planet DROP DEFAULT;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "planet",
                table: "chapters");
        }
    }
}
