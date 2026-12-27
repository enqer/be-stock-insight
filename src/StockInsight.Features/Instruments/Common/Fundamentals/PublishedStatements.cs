using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.Common.Fundamentals;

public static class PublishedStatements
{
    private const string OfCompanySql = """
        SELECT *
        FROM statements
        WHERE company_id = @CompanyId
          AND financial_profile = @FinancialProfile
          AND (published_at IS NULL OR published_at <= fetched_at)
        """;

    private const string OfAllCompaniesSql = """
        SELECT *
        FROM statements
        WHERE financial_profile = @FinancialProfile
          AND (published_at IS NULL OR published_at <= fetched_at)
        """;

    public static async Task<IReadOnlyList<Statement>> OfCompanyAsync(
        ISqlRepository sql, Guid companyId, FinancialProfile profile, CancellationToken cancellationToken)
    {
        var parameters = new { CompanyId = companyId, FinancialProfile = profile };
        return profile == FinancialProfile.Bank
            ? await sql.QueryAsync<BankStatement>(OfCompanySql, parameters, cancellationToken)
            : await sql.QueryAsync<StandardStatement>(OfCompanySql, parameters, cancellationToken);
    }

    public static async Task<IReadOnlyList<Statement>> OfAllCompaniesAsync(ISqlRepository sql, CancellationToken cancellationToken) =>
    [
        .. await sql.QueryAsync<StandardStatement>(OfAllCompaniesSql, new { FinancialProfile = FinancialProfile.Standard }, cancellationToken),
        .. await sql.QueryAsync<BankStatement>(OfAllCompaniesSql, new { FinancialProfile = FinancialProfile.Bank }, cancellationToken),
    ];
}
