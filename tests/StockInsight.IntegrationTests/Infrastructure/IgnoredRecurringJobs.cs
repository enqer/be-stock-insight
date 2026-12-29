using Hangfire;
using Hangfire.Common;

namespace StockInsight.IntegrationTests.Infrastructure;

public sealed class IgnoredRecurringJobs : IRecurringJobManager
{
    public void AddOrUpdate(string recurringJobId, Job job, string cronExpression, RecurringJobOptions options)
    {
    }

    public void Trigger(string recurringJobId)
    {
    }

    public void RemoveIfExists(string recurringJobId)
    {
    }
}
