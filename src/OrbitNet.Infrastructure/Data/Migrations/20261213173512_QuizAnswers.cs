using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrbitNet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class QuizAnswers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "communication_level",
                table: "user_chapter_progress");

            migrationBuilder.DropColumn(
                name: "answers",
                table: "quiz_attempts");

            migrationBuilder.AddColumn<bool>(
                name: "quiz_passed",
                table: "user_chapter_progress",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Quiz artık bölümü tamamlamıyor; eski kurala göre tamamlanan bölümler geri alınır.
            migrationBuilder.Sql(
                """
                UPDATE user_chapter_progress
                SET status = 'in_progress', completed_at = NULL, quiz_passed = best_score >= 3
                """);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "completed_at",
                table: "quiz_attempts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.CreateTable(
                name: "quiz_answers",
                columns: table => new
                {
                    attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    question_id = table.Column<Guid>(type: "uuid", nullable: false),
                    selected_index = table.Column<int>(type: "integer", nullable: false),
                    is_correct = table.Column<bool>(type: "boolean", nullable: false),
                    answered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_quiz_answers", x => new { x.attempt_id, x.question_id });
                    table.ForeignKey(
                        name: "fk_quiz_answers_quiz_attempts_attempt_id",
                        column: x => x.attempt_id,
                        principalTable: "quiz_attempts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_quiz_answers_quiz_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "quiz_questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_quiz_answers_question_id",
                table: "quiz_answers",
                column: "question_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "quiz_answers");

            migrationBuilder.DropColumn(
                name: "quiz_passed",
                table: "user_chapter_progress");

            migrationBuilder.AddColumn<int>(
                name: "communication_level",
                table: "user_chapter_progress",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "completed_at",
                table: "quiz_attempts",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AddColumn<JsonElement>(
                name: "answers",
                table: "quiz_attempts",
                type: "jsonb",
                nullable: false,
                defaultValue: JsonDocument.Parse("[]").RootElement);
        }
    }
}
