using StockInsight.Features.Common.Jobs;

namespace StockInsight.Features.Portfolios.RunSystemPortfolio;

public static partial class RunSystemPortfolio
{
    internal sealed class Job(Handler handler) : IJob
    {
        public Task RunAsync(CancellationToken cancellationToken) => handler.HandleAsync(cancellationToken);
    }
}
