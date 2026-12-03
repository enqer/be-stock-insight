using System.Reflection;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;

namespace StockInsight.Domain.Tests;

public sealed class NumericTypeRuleTests
{
    private const string LedgerNamespace = "StockInsight.Domain.Aggregates.Portfolios";

    [Fact]
    public void Should_UseDoubleInAlgorithmAndItsInputsAndDecimalOnlyInPortfolioLedger()
    {
        // Arrange
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                                 | BindingFlags.Static | BindingFlags.DeclaredOnly;

        // Act
        var offenders = typeof(Quarter).Assembly.GetTypes()
            .SelectMany(x =>
                x.GetProperties(all).Select(y => (Type: x, Member: $"{x.Name}.{y.Name}", y.PropertyType))
                    .Concat(x.GetFields(all).Select(y => (Type: x, Member: $"{x.Name}.{y.Name}", y.FieldType)))
                    .Concat(x.GetMethods(all).SelectMany(y => y.GetParameters()
                        .Select(parameter => (Type: x, Member: $"{x.Name}.{y.Name}({parameter.Name})", parameter.ParameterType))
                        .Append((Type: x, Member: $"{x.Name}.{y.Name}()", y.ReturnType)))))
            .Where(x => Forbidden(x.Type, x.Item3))
            .Select(x => x.Member)
            .ToList();

        // Assert
        offenders.ShouldBeEmpty();
    }

    private static bool Forbidden(Type owner, Type member)
    {
        var type = Nullable.GetUnderlyingType(member) ?? member;
        var ledger = owner.Namespace?.StartsWith(LedgerNamespace, StringComparison.Ordinal) == true;
        return type == typeof(float) || type == typeof(Half) || type == (ledger ? typeof(double) : typeof(decimal));
    }
}
