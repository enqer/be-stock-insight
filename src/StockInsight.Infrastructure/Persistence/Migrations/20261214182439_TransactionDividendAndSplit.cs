using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockInsight.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TransactionDividendAndSplit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "split_new_shares",
                table: "transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "split_old_shares",
                table: "transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_transactions_dividend_has_instrument",
                table: "transactions",
                sql: "kind <> 5 OR instrument_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_transactions_split_has_share_counts",
                table: "transactions",
                sql: "(kind = 6) = (instrument_id IS NOT NULL AND split_old_shares IS NOT NULL AND split_new_shares IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_transactions_dividend_has_instrument",
                table: "transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_transactions_split_has_share_counts",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "split_new_shares",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "split_old_shares",
                table: "transactions");
        }
    }
}
