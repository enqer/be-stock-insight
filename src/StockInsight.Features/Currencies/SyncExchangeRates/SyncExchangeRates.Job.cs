using StockInsight.Features.Common.Jobs;

namespace StockInsight.Features.Currencies.SyncExchangeRates;

public static partial class SyncExchangeRates
{
    internal sealed class Job(Handler handler) : IJob
    {
        public Task RunAsync(CancellationToken cancellationToken) => handler.HandleAsync(cancellationToken);
    }
}
