using StockInsight.Infrastructure.Providers.Financial;
using StockInsight.Infrastructure.Providers.Financial.Models;

namespace StockInsight.IntegrationTests.Features.Statements;

internal sealed class FakeFinancialProvider(CompanyDto company, CompanyDetailsDto details) : IFinancialProvider
{
    public Task<IReadOnlyList<CompanyDto>> FetchCompaniesAsync() => Task.FromResult<IReadOnlyList<CompanyDto>>([company]);

    public Task<CompanyDetailsDto> FetchCompanyAsync(string slug) => Task.FromResult(details);
}
