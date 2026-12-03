using StockInsight.Domain.Aggregates.Macro.Enums;

namespace StockInsight.Infrastructure.Macro.Models;

public sealed record MacroIndicatorDescription(string Country, string Code, string? Name, MacroIndicatorKind? Kind, MacroUnit? Unit);
