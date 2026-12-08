using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockInsight.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Users : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "companies", "decision_runs", "portfolios", "transactions" })
            {
                migrationBuilder.Sql($"""
                    ALTER TABLE {table}
                        ALTER COLUMN created_by_id TYPE uuid USING '00000000-0000-0000-0000-000000000001'::uuid,
                        ALTER COLUMN updated_by_id TYPE uuid USING '00000000-0000-0000-0000-000000000001'::uuid,
                        ALTER COLUMN deleted_by_id TYPE uuid USING CASE WHEN deleted_by_id IS NULL THEN NULL ELSE '00000000-0000-0000-0000-000000000001'::uuid END;
                    """);
            }

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "users",
                columns: new[] { "id", "created_at", "email", "user_name" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000001"), new DateTimeOffset(new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "system" });

            migrationBuilder.CreateIndex(
                name: "ix_transactions_created_by_id",
                table: "transactions",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_deleted_by_id",
                table: "transactions",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_updated_by_id",
                table: "transactions",
                column: "updated_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_created_by_id",
                table: "portfolios",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_deleted_by_id",
                table: "portfolios",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_updated_by_id",
                table: "portfolios",
                column: "updated_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_decision_runs_created_by_id",
                table: "decision_runs",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_decision_runs_deleted_by_id",
                table: "decision_runs",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_decision_runs_updated_by_id",
                table: "decision_runs",
                column: "updated_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_companies_created_by_id",
                table: "companies",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_companies_deleted_by_id",
                table: "companies",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_companies_updated_by_id",
                table: "companies",
                column: "updated_by_id");

            migrationBuilder.AddForeignKey(
                name: "fk_companies_users_created_by_id",
                table: "companies",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_companies_users_deleted_by_id",
                table: "companies",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_companies_users_updated_by_id",
                table: "companies",
                column: "updated_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_decision_runs_users_created_by_id",
                table: "decision_runs",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_decision_runs_users_deleted_by_id",
                table: "decision_runs",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_decision_runs_users_updated_by_id",
                table: "decision_runs",
                column: "updated_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_portfolios_users_created_by_id",
                table: "portfolios",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_portfolios_users_deleted_by_id",
                table: "portfolios",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_portfolios_users_updated_by_id",
                table: "portfolios",
                column: "updated_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_users_created_by_id",
                table: "transactions",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_users_deleted_by_id",
                table: "transactions",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_users_updated_by_id",
                table: "transactions",
                column: "updated_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("audit columns cannot be converted back to integer user ids: the integers never identified real users");
        }
    }
}
