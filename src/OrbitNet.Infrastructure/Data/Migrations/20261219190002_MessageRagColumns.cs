using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrbitNet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MessageRagColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "input_tokens",
                table: "messages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_complete",
                table: "messages",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<long>(
                name: "latency_ms",
                table: "messages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "output_tokens",
                table: "messages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "rag_condition",
                table: "messages",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "input_tokens",
                table: "messages");

            migrationBuilder.DropColumn(
                name: "is_complete",
                table: "messages");

            migrationBuilder.DropColumn(
                name: "latency_ms",
                table: "messages");

            migrationBuilder.DropColumn(
                name: "output_tokens",
                table: "messages");

            migrationBuilder.DropColumn(
                name: "rag_condition",
                table: "messages");
        }
    }
}
