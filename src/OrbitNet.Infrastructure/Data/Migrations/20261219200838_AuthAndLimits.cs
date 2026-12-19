using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrbitNet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AuthAndLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "anon_id",
                table: "rate_limit_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "anon_id",
                table: "conversations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_rate_limit_events_anon_id_kind_created_at",
                table: "rate_limit_events",
                columns: new[] { "anon_id", "kind", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_rate_limit_events_ip_hash_kind_created_at",
                table: "rate_limit_events",
                columns: new[] { "ip_hash", "kind", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_rate_limit_events_user_id_kind_created_at",
                table: "rate_limit_events",
                columns: new[] { "user_id", "kind", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_messages_created_at",
                table: "messages",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_conversations_anon_id",
                table: "conversations",
                column: "anon_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_rate_limit_events_anon_id_kind_created_at",
                table: "rate_limit_events");

            migrationBuilder.DropIndex(
                name: "ix_rate_limit_events_ip_hash_kind_created_at",
                table: "rate_limit_events");

            migrationBuilder.DropIndex(
                name: "ix_rate_limit_events_user_id_kind_created_at",
                table: "rate_limit_events");

            migrationBuilder.DropIndex(
                name: "ix_messages_created_at",
                table: "messages");

            migrationBuilder.DropIndex(
                name: "ix_conversations_anon_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "anon_id",
                table: "rate_limit_events");

            migrationBuilder.DropColumn(
                name: "anon_id",
                table: "conversations");
        }
    }
}
