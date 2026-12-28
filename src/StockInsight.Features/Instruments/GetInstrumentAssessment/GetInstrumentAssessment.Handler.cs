using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Decisions.Common;
using StockInsight.Features.Instruments.GetInstrumentAssessment.Enums;
using StockInsight.Features.Instruments.GetInstrumentAssessment.Models;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Instruments.GetInstrumentAssessment;

public static partial class GetInstrumentAssessment
{
    internal sealed class Handler(ISqlRepository sql, DecisionUniverseLoader loader, TimeProvider time) : IHandler
    {
        public async Task<Response?> HandleAsync(string ticker, CancellationToken cancellationToken)
        {
            var symbol = new Ticker(ticker);
            if (await sql.QuerySingleOrDefaultAsync<StockRow>(StockRow.Sql, new { Ticker = symbol.Symbol }, cancellationToken) is not { } stock)
            {
                return null;
            }

            if (stock.FinancialProfile == FinancialProfile.Bank)
            {
                return new Response(AssessmentStatus.Bank, RejectionStage: null, RejectionDetail: null, LatestDecision: null, History: []);
            }

            var today = MarketTime.Today(time);
            var onlyThisStock = new HashSet<string>(StringComparer.Ordinal) { symbol.Symbol };
            var outcome = (await loader.EvaluateAsync(RiskFreeRateIndicator.TenYearBondYieldCode, onlyThisStock, today, cancellationToken)).Single();
            if (outcome is RejectedCompany rejected)
            {
                return new Response(AssessmentStatus.Rejected, rejected.Stage, rejected.Reason, LatestDecision: null, History: []);
            }

            var series = ((AcceptedCompany)outcome).Series;
            return new Response(
                AssessmentStatus.Assessed,
                RejectionStage: null,
                RejectionDetail: null,
                DecisionOf(series[^1]),
                [.. series.Select(x => new HistoryPoint(x.PublicationDate, x.PeriodLabel, x.Returns.Roic, x.CostOfCapital.Wacc?.Rate, EntryGate.Evaluate(x).Reason))]);
        }
    }
}
