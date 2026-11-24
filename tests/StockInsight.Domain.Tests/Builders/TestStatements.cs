using System.Reflection;
using StockInsight.Domain.Aggregates.Companies;

namespace StockInsight.Domain.Tests.Builders;

internal static class TestStatements
{
    public static readonly DateOnly Period = new(2026, 6, 30);
    private static readonly DateOnly _fetchedAt = new(2026, 10, 1);
    public static readonly DateOnly PublishedAt = new(2026, 8, 20);

    public static StandardStatement Standard(Dictionary<string, double?>? values = null, Guid? companyId = null, DateOnly? period = null, DateOnly? fetchedAt = null) =>
        Create<StandardStatement>(values, companyId, period, fetchedAt, PublishedAt);

    public static BankStatement Bank() => Create<BankStatement>(null, null, null, null, PublishedAt);

    public static TStatement Create<TStatement>(
        Dictionary<string, double?>? values, Guid? companyId, DateOnly? period, DateOnly? fetchedAt, DateOnly? publishedAt)
        where TStatement : Statement
    {
        var create = FactoryOf<TStatement>();
        var known = ValueFields<TStatement>();
        var unknown = values?.Keys.FirstOrDefault(x => !known.Contains(x));
        if (unknown is not null)
        {
            throw new ArgumentException($"{typeof(TStatement).Name}.Create has no field {unknown}", nameof(values));
        }

        var arguments = create.GetParameters().Select(x => x.Name switch
        {
            "companyId" => companyId ?? Guid.Empty,
            "period" => period ?? Period,
            "fetchedAt" => fetchedAt ?? _fetchedAt,
            "publishedAt" => publishedAt,
            _ => (object?)values?.GetValueOrDefault(FieldOf(x)),
        }).ToArray();

        return (TStatement)create.Invoke(null, arguments)!;
    }

    public static IReadOnlyList<string> ValueFields<TStatement>()
        where TStatement : Statement =>
        [.. FactoryOf<TStatement>().GetParameters().Where(x => x.ParameterType == typeof(double?)).Select(FieldOf)];

    private static MethodInfo FactoryOf<TStatement>() => typeof(TStatement).GetMethod("Create", BindingFlags.Public | BindingFlags.Static)!;

    private static string FieldOf(ParameterInfo parameter) => char.ToUpperInvariant(parameter.Name![0]) + parameter.Name[1..];
}
