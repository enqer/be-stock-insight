using StockInsight.Features.Instruments.Common.Fundamentals.Enums;

namespace StockInsight.Features.Instruments.Common.Fundamentals.Models;

public sealed record BridgeFactor(BridgeFactorKind Kind, double Amount);
