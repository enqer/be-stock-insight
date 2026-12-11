using StockInsight.Domain.Aggregates.Companies;

namespace StockInsight.Features.Instruments.Common.Fundamentals.Models;

public sealed record KnownFundamentals(
    DateOnly PublicationDay,
    Statement LatestReport,
    double? SplitAdjustedShares,
    IReadOnlyList<Statement>? LastFourQuarters,
    IReadOnlyList<Statement>? PreviousFourQuarters);
