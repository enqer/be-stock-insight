using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockInsight.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PortfolioOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE portfolios ADD COLUMN owner_id uuid;
                UPDATE portfolios SET owner_id = '00000000-0000-0000-0000-000000000001' WHERE kind = 2;
                ALTER TABLE portfolios ALTER COLUMN owner_id SET NOT NULL;
                DROP INDEX ix_portfolios_kind;
                ALTER TABLE portfolios DROP COLUMN kind;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_owner_id",
                table: "portfolios",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_system_owner",
                table: "portfolios",
                column: "owner_id",
                unique: true,
                filter: "owner_id = '00000000-0000-0000-0000-000000000001'");

            migrationBuilder.AddForeignKey(
                name: "fk_portfolios_users_owner_id",
                table: "portfolios",
                column: "owner_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_portfolios_users_owner_id",
                table: "portfolios");

            migrationBuilder.DropIndex(
                name: "ix_portfolios_owner_id",
                table: "portfolios");

            migrationBuilder.DropIndex(
                name: "ix_portfolios_system_owner",
                table: "portfolios");

            migrationBuilder.Sql("""
                ALTER TABLE portfolios ADD COLUMN kind integer;
                UPDATE portfolios SET kind = CASE WHEN owner_id = '00000000-0000-0000-0000-000000000001' THEN 2 ELSE 1 END;
                ALTER TABLE portfolios ALTER COLUMN kind SET NOT NULL;
                ALTER TABLE portfolios DROP COLUMN owner_id;
                CREATE UNIQUE INDEX ix_portfolios_kind ON portfolios (kind) WHERE kind = 2;
                """);
        }
    }
}
