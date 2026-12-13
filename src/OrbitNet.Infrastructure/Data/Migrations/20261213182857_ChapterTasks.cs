using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrbitNet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChapterTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chapter_sections");

            migrationBuilder.CreateTable(
                name: "chapter_tasks",
                columns: table => new
                {
                    chapter_id = table.Column<int>(type: "integer", nullable: false),
                    key = table.Column<string>(type: "text", nullable: false),
                    ordinal = table.Column<int>(type: "integer", nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    section_anchor = table.Column<string>(type: "text", nullable: false),
                    goal = table.Column<string>(type: "text", nullable: false),
                    summary = table.Column<string>(type: "text", nullable: false),
                    starter_questions = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    exercise = table.Column<JsonElement>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chapter_tasks", x => new { x.chapter_id, x.key });
                    table.ForeignKey(
                        name: "fk_chapter_tasks_chapters_chapter_id",
                        column: x => x.chapter_id,
                        principalTable: "chapters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_task_progress",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    chapter_id = table.Column<int>(type: "integer", nullable: false),
                    task_key = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    hints_used = table.Column<int>(type: "integer", nullable: false),
                    solution_revealed = table.Column<bool>(type: "boolean", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_task_progress", x => new { x.user_id, x.chapter_id, x.task_key });
                    table.ForeignKey(
                        name: "fk_user_task_progress_chapter_tasks_chapter_id_task_key",
                        columns: x => new { x.chapter_id, x.task_key },
                        principalTable: "chapter_tasks",
                        principalColumns: new[] { "chapter_id", "key" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_task_progress_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_chapter_tasks_chapter_id",
                table: "chapter_tasks",
                column: "chapter_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_task_progress_chapter_id_task_key",
                table: "user_task_progress",
                columns: new[] { "chapter_id", "task_key" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_task_progress");

            migrationBuilder.DropTable(
                name: "chapter_tasks");

            migrationBuilder.CreateTable(
                name: "chapter_sections",
                columns: table => new
                {
                    chapter_id = table.Column<int>(type: "integer", nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    section_anchor = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chapter_sections", x => new { x.chapter_id, x.url, x.section_anchor });
                    table.ForeignKey(
                        name: "fk_chapter_sections_chapters_chapter_id",
                        column: x => x.chapter_id,
                        principalTable: "chapters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_chapter_sections_chapter_id",
                table: "chapter_sections",
                column: "chapter_id");
        }
    }
}
