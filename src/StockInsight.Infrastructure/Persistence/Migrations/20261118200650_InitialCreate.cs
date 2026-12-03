using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockInsight.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "macro_indicators",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: true),
                    unit = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_macro_indicators", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "portfolios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    created_by_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by_id = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_by_id = table.Column<int>(type: "integer", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_portfolios", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sectors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    macro_sector = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sectors", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "macro_indicator_values",
                columns: table => new
                {
                    indicator_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period = table.Column<DateOnly>(type: "date", nullable: false),
                    fetched_at = table.Column<DateOnly>(type: "date", nullable: false),
                    value = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_macro_indicator_values", x => new { x.indicator_id, x.period, x.fetched_at });
                    table.ForeignKey(
                        name: "fk_macro_indicator_values_macro_indicators_indicator_id",
                        column: x => x.indicator_id,
                        principalTable: "macro_indicators",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "decision_runs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decision_date = table.Column<DateOnly>(type: "date", nullable: false),
                    executed_on = table.Column<DateOnly>(type: "date", nullable: false),
                    created_by_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by_id = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_by_id = table.Column<int>(type: "integer", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_decision_runs", x => x.id);
                    table.ForeignKey(
                        name: "fk_decision_runs_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalTable: "portfolios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "companies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    financial_profile = table.Column<int>(type: "integer", nullable: false),
                    sector_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by_id = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_by_id = table.Column<int>(type: "integer", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_companies", x => x.id);
                    table.ForeignKey(
                        name: "fk_companies_sectors_sector_id",
                        column: x => x.sector_id,
                        principalTable: "sectors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "instruments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticker = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    isin = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    company_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instruments", x => x.id);
                    table.CheckConstraint("ck_instruments_stock_has_company", "(kind = 1) = (company_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_instruments_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "statements",
                columns: table => new
                {
                    company_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period = table.Column<DateOnly>(type: "date", nullable: false),
                    fetched_at = table.Column<DateOnly>(type: "date", nullable: false),
                    published_at = table.Column<DateOnly>(type: "date", nullable: true),
                    other_operating_income = table.Column<double>(type: "double precision", nullable: true),
                    other_operating_expenses = table.Column<double>(type: "double precision", nullable: true),
                    profit_before_tax = table.Column<double>(type: "double precision", nullable: true),
                    discontinued_operations = table.Column<double>(type: "double precision", nullable: true),
                    net_profit = table.Column<double>(type: "double precision", nullable: true),
                    operating_cash_flow = table.Column<double>(type: "double precision", nullable: true),
                    depreciation = table.Column<double>(type: "double precision", nullable: true),
                    capex = table.Column<double>(type: "double precision", nullable: true),
                    dividends = table.Column<double>(type: "double precision", nullable: true),
                    equity = table.Column<double>(type: "double precision", nullable: true),
                    minority_interests = table.Column<double>(type: "double precision", nullable: true),
                    shares = table.Column<double>(type: "double precision", nullable: true),
                    share_issue = table.Column<double>(type: "double precision", nullable: true),
                    total_assets = table.Column<double>(type: "double precision", nullable: true),
                    financial_profile = table.Column<int>(type: "integer", nullable: false),
                    interest_income = table.Column<double>(type: "double precision", nullable: true),
                    interest_expense = table.Column<double>(type: "double precision", nullable: true),
                    net_interest_income = table.Column<double>(type: "double precision", nullable: true),
                    net_fee_income = table.Column<double>(type: "double precision", nullable: true),
                    dividend_income = table.Column<double>(type: "double precision", nullable: true),
                    trading_result = table.Column<double>(type: "double precision", nullable: true),
                    other_financial_instruments_result = table.Column<double>(type: "double precision", nullable: true),
                    loan_impairment = table.Column<double>(type: "double precision", nullable: true),
                    administrative_expenses = table.Column<double>(type: "double precision", nullable: true),
                    operating_profit = table.Column<double>(type: "double precision", nullable: true),
                    share_of_associates_profit = table.Column<double>(type: "double precision", nullable: true),
                    customer_loans = table.Column<double>(type: "double precision", nullable: true),
                    customer_deposits = table.Column<double>(type: "double precision", nullable: true),
                    revenue = table.Column<double>(type: "double precision", nullable: true),
                    gross_profit_on_sales = table.Column<double>(type: "double precision", nullable: true),
                    selling_expenses = table.Column<double>(type: "double precision", nullable: true),
                    general_and_administrative_expenses = table.Column<double>(type: "double precision", nullable: true),
                    profit_on_sales = table.Column<double>(type: "double precision", nullable: true),
                    ebit = table.Column<double>(type: "double precision", nullable: true),
                    financial_income = table.Column<double>(type: "double precision", nullable: true),
                    financial_expenses = table.Column<double>(type: "double precision", nullable: true),
                    ebitda = table.Column<double>(type: "double precision", nullable: true),
                    investing_cash_flow = table.Column<double>(type: "double precision", nullable: true),
                    financing_cash_flow = table.Column<double>(type: "double precision", nullable: true),
                    lease_payments = table.Column<double>(type: "double precision", nullable: true),
                    total_cash_flow = table.Column<double>(type: "double precision", nullable: true),
                    non_current_assets = table.Column<double>(type: "double precision", nullable: true),
                    current_assets = table.Column<double>(type: "double precision", nullable: true),
                    inventories = table.Column<double>(type: "double precision", nullable: true),
                    trade_receivables = table.Column<double>(type: "double precision", nullable: true),
                    other_current_assets = table.Column<double>(type: "double precision", nullable: true),
                    short_term_investments = table.Column<double>(type: "double precision", nullable: true),
                    cash = table.Column<double>(type: "double precision", nullable: true),
                    non_current_liabilities = table.Column<double>(type: "double precision", nullable: true),
                    current_liabilities = table.Column<double>(type: "double precision", nullable: true),
                    long_term_borrowings = table.Column<double>(type: "double precision", nullable: true),
                    short_term_borrowings = table.Column<double>(type: "double precision", nullable: true),
                    long_term_lease_liabilities = table.Column<double>(type: "double precision", nullable: true),
                    short_term_lease_liabilities = table.Column<double>(type: "double precision", nullable: true),
                    long_term_trade_payables = table.Column<double>(type: "double precision", nullable: true),
                    short_term_trade_payables = table.Column<double>(type: "double precision", nullable: true),
                    long_term_bonds = table.Column<double>(type: "double precision", nullable: true),
                    short_term_bonds = table.Column<double>(type: "double precision", nullable: true),
                    other_long_term_liabilities = table.Column<double>(type: "double precision", nullable: true),
                    other_short_term_liabilities = table.Column<double>(type: "double precision", nullable: true),
                    share_capital = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_statements", x => new { x.company_id, x.period, x.fetched_at });
                    table.ForeignKey(
                        name: "fk_statements_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "daily_prices",
                columns: table => new
                {
                    instrument_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    close = table.Column<double>(type: "double precision", nullable: false),
                    volume = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_daily_prices", x => new { x.instrument_id, x.date });
                    table.ForeignKey(
                        name: "fk_daily_prices_instruments_instrument_id",
                        column: x => x.instrument_id,
                        principalTable: "instruments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "decision_ranking_entries",
                columns: table => new
                {
                    decision_run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    instrument_id = table.Column<Guid>(type: "uuid", nullable: false),
                    score = table.Column<double>(type: "double precision", nullable: false),
                    headroom_percentile = table.Column<double>(type: "double precision", nullable: false),
                    roiic_percentile = table.Column<double>(type: "double precision", nullable: false),
                    cash_conversion_percentile = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_decision_ranking_entries", x => new { x.decision_run_id, x.position });
                    table.ForeignKey(
                        name: "fk_decision_ranking_entries_decision_runs_decision_run_id",
                        column: x => x.decision_run_id,
                        principalTable: "decision_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_decision_ranking_entries_instruments_instrument_id",
                        column: x => x.instrument_id,
                        principalTable: "instruments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "decision_verdicts",
                columns: table => new
                {
                    decision_run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    instrument_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    period_end = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_decision_verdicts", x => new { x.decision_run_id, x.instrument_id });
                    table.ForeignKey(
                        name: "fk_decision_verdicts_decision_runs_decision_run_id",
                        column: x => x.decision_run_id,
                        principalTable: "decision_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_decision_verdicts_instruments_instrument_id",
                        column: x => x.instrument_id,
                        principalTable: "instruments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    instrument_id = table.Column<Guid>(type: "uuid", nullable: true),
                    quantity = table.Column<decimal>(type: "numeric", nullable: true),
                    price = table.Column<decimal>(type: "numeric", nullable: true),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    fee = table.Column<decimal>(type: "numeric", nullable: false),
                    created_by_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by_id = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_by_id = table.Column<int>(type: "integer", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_transactions", x => x.id);
                    table.CheckConstraint("ck_transactions_trade_has_instrument", "(kind IN (3, 4)) = (instrument_id IS NOT NULL AND quantity IS NOT NULL AND price IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_transactions_instruments_instrument_id",
                        column: x => x.instrument_id,
                        principalTable: "instruments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transactions_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalTable: "portfolios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_companies_sector_id",
                table: "companies",
                column: "sector_id");

            migrationBuilder.CreateIndex(
                name: "ix_companies_slug",
                table: "companies",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_decision_ranking_entries_decision_run_id_instrument_id",
                table: "decision_ranking_entries",
                columns: new[] { "decision_run_id", "instrument_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_decision_ranking_entries_instrument_id",
                table: "decision_ranking_entries",
                column: "instrument_id");

            migrationBuilder.CreateIndex(
                name: "ix_decision_runs_portfolio_id_decision_date",
                table: "decision_runs",
                columns: new[] { "portfolio_id", "decision_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_decision_verdicts_instrument_id",
                table: "decision_verdicts",
                column: "instrument_id");

            migrationBuilder.CreateIndex(
                name: "ix_instruments_company_id",
                table: "instruments",
                column: "company_id",
                unique: true,
                filter: "company_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_instruments_ticker",
                table: "instruments",
                column: "ticker",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_macro_indicators_country_code",
                table: "macro_indicators",
                columns: new[] { "country", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_kind",
                table: "portfolios",
                column: "kind",
                unique: true,
                filter: "kind = 2");

            migrationBuilder.CreateIndex(
                name: "ix_sectors_macro_sector_name",
                table: "sectors",
                columns: new[] { "macro_sector", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_transactions_instrument_id",
                table: "transactions",
                column: "instrument_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_portfolio_id",
                table: "transactions",
                column: "portfolio_id");

            migrationBuilder.Sql("""
                CREATE FUNCTION reject_source_mutation() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'table % is append-only (% rejected): a correction is a new row', TG_TABLE_NAME, TG_OP;
                END $$;
                CREATE TRIGGER statements_append_only BEFORE UPDATE OR DELETE ON statements
                    FOR EACH ROW EXECUTE FUNCTION reject_source_mutation();
                CREATE TRIGGER daily_prices_append_only BEFORE UPDATE OR DELETE ON daily_prices
                    FOR EACH ROW EXECUTE FUNCTION reject_source_mutation();
                CREATE TRIGGER macro_indicator_values_append_only BEFORE UPDATE OR DELETE ON macro_indicator_values
                    FOR EACH ROW EXECUTE FUNCTION reject_source_mutation();
                CREATE TRIGGER statements_no_truncate BEFORE TRUNCATE ON statements
                    FOR EACH STATEMENT EXECUTE FUNCTION reject_source_mutation();
                CREATE TRIGGER daily_prices_no_truncate BEFORE TRUNCATE ON daily_prices
                    FOR EACH STATEMENT EXECUTE FUNCTION reject_source_mutation();
                CREATE TRIGGER macro_indicator_values_no_truncate BEFORE TRUNCATE ON macro_indicator_values
                    FOR EACH STATEMENT EXECUTE FUNCTION reject_source_mutation();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS macro_indicator_values_no_truncate ON macro_indicator_values;
                DROP TRIGGER IF EXISTS daily_prices_no_truncate ON daily_prices;
                DROP TRIGGER IF EXISTS statements_no_truncate ON statements;
                DROP TRIGGER IF EXISTS macro_indicator_values_append_only ON macro_indicator_values;
                DROP TRIGGER IF EXISTS daily_prices_append_only ON daily_prices;
                DROP TRIGGER IF EXISTS statements_append_only ON statements;
                DROP FUNCTION IF EXISTS reject_source_mutation();
                """);

            migrationBuilder.DropTable(
                name: "daily_prices");

            migrationBuilder.DropTable(
                name: "decision_ranking_entries");

            migrationBuilder.DropTable(
                name: "decision_verdicts");

            migrationBuilder.DropTable(
                name: "macro_indicator_values");

            migrationBuilder.DropTable(
                name: "statements");

            migrationBuilder.DropTable(
                name: "transactions");

            migrationBuilder.DropTable(
                name: "decision_runs");

            migrationBuilder.DropTable(
                name: "macro_indicators");

            migrationBuilder.DropTable(
                name: "instruments");

            migrationBuilder.DropTable(
                name: "portfolios");

            migrationBuilder.DropTable(
                name: "companies");

            migrationBuilder.DropTable(
                name: "sectors");
        }
    }
}
