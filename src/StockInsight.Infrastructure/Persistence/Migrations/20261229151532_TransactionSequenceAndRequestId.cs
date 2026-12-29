using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockInsight.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TransactionSequenceAndRequestId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_transactions_portfolios_portfolio_id",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_transactions_portfolio_id",
                table: "transactions");

            migrationBuilder.AddColumn<Guid>(
                name: "request_id",
                table: "transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "sequence",
                table: "transactions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE transactions
                SET sequence = numbered.position
                FROM (
                    SELECT id, row_number() OVER (PARTITION BY portfolio_id ORDER BY created_at, id) AS position
                    FROM transactions
                ) numbered
                WHERE transactions.id = numbered.id;
                ALTER TABLE transactions ALTER COLUMN sequence DROP DEFAULT;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_transactions_portfolio_id_request_id",
                table: "transactions",
                columns: new[] { "portfolio_id", "request_id" },
                unique: true,
                filter: "request_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_portfolio_id_sequence",
                table: "transactions",
                columns: new[] { "portfolio_id", "sequence" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_portfolios_portfolio_id",
                table: "transactions",
                column: "portfolio_id",
                principalTable: "portfolios",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_transactions_portfolios_portfolio_id",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_transactions_portfolio_id_request_id",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_transactions_portfolio_id_sequence",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "request_id",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "sequence",
                table: "transactions");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_portfolio_id",
                table: "transactions",
                column: "portfolio_id");

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_portfolios_portfolio_id",
                table: "transactions",
                column: "portfolio_id",
                principalTable: "portfolios",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
