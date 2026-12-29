using StockInsight.Domain.Aggregates.Common;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Aggregates.Portfolios.Models;

namespace StockInsight.Domain.Aggregates.Portfolios;

public sealed class Transaction : AuditableEntity
{
    public const int MoneyDecimals = 2;
    public const int QuantityDecimals = 6;

    private Transaction()
    {
    }

    public Guid Id { get; private init; }
    public Guid PortfolioId { get; private init; }
    public int Sequence { get; private init; }
    public Guid? RequestId { get; private init; }
    public DateOnly Date { get; private init; }
    public TransactionKind Kind { get; private init; }
    public Guid? InstrumentId { get; private init; }
    public decimal? Quantity { get; private init; }
    public decimal? Price { get; private init; }
    public decimal Amount { get; private init; }
    public decimal Fee { get; private init; }
    public int? SplitOldShares { get; private init; }
    public int? SplitNewShares { get; private init; }

    internal decimal NetDeposit => Kind switch
    {
        TransactionKind.Deposit => Amount,
        TransactionKind.Withdrawal => -Amount,
        TransactionKind.Buy or TransactionKind.Sell or TransactionKind.Dividend or TransactionKind.Split => 0,
        _ => throw new InvalidOperationException($"unknown transaction kind {Kind}"),
    };

    internal decimal CashChange => Kind switch
    {
        TransactionKind.Deposit => Amount,
        TransactionKind.Withdrawal => -Amount,
        TransactionKind.Buy => -(Amount + Fee),
        TransactionKind.Sell => Amount - Fee,
        TransactionKind.Dividend => Amount,
        TransactionKind.Split => 0,
        _ => throw new InvalidOperationException($"unknown transaction kind {Kind}"),
    };

    internal decimal QuantityAfter(decimal held) => Kind switch
    {
        TransactionKind.Buy => held + Quantity!.Value,
        TransactionKind.Sell => held - Quantity!.Value,
        TransactionKind.Split when held > 0 =>
            decimal.Round(held * SplitNewShares!.Value / SplitOldShares!.Value, QuantityDecimals, MidpointRounding.ToZero),
        TransactionKind.Split => throw new InvalidOperationException($"no shares of instrument {InstrumentId} to split on {Date:yyyy-MM-dd}"),
        _ => held,
    };

    public static decimal? TradableQuantity(decimal units, decimal price)
    {
        var quantity = decimal.Round(units, QuantityDecimals, MidpointRounding.ToZero);
        return quantity > 0 && AmountOf(quantity, price) > 0 ? quantity : null;
    }

    internal static Transaction CashFlow(LedgerPosition position, DateOnly date, TransactionKind kind, decimal amount)
    {
        EnsurePositive(amount, nameof(amount));
        EnsureAtMostDecimals(amount, MoneyDecimals, nameof(amount));

        return new Transaction
        {
            Id = Guid.CreateVersion7(),
            PortfolioId = position.PortfolioId,
            Sequence = position.Sequence,
            RequestId = position.RequestId,
            Date = date,
            Kind = kind,
            Amount = amount,
        };
    }

    internal static Transaction Trade(
        LedgerPosition position, DateOnly date, TransactionKind kind, Guid instrumentId, decimal quantity, decimal price, decimal fee)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureAtMostDecimals(quantity, QuantityDecimals, nameof(quantity));
        EnsurePositive(price, nameof(price));
        EnsureNotNegative(fee, nameof(fee));
        EnsureAtMostDecimals(fee, MoneyDecimals, nameof(fee));

        var amount = AmountOf(quantity, price);
        EnsurePositive(amount, nameof(amount));

        return new Transaction
        {
            Id = Guid.CreateVersion7(),
            PortfolioId = position.PortfolioId,
            Sequence = position.Sequence,
            RequestId = position.RequestId,
            Date = date,
            Kind = kind,
            InstrumentId = instrumentId,
            Quantity = quantity,
            Price = price,
            Amount = amount,
            Fee = fee,
        };
    }

    internal static Transaction Dividend(LedgerPosition position, DateOnly date, Guid instrumentId, decimal amount)
    {
        EnsurePositive(amount, nameof(amount));
        EnsureAtMostDecimals(amount, MoneyDecimals, nameof(amount));

        return new Transaction
        {
            Id = Guid.CreateVersion7(),
            PortfolioId = position.PortfolioId,
            Sequence = position.Sequence,
            RequestId = position.RequestId,
            Date = date,
            Kind = TransactionKind.Dividend,
            InstrumentId = instrumentId,
            Amount = amount,
        };
    }

    internal static Transaction Split(LedgerPosition position, DateOnly date, Guid instrumentId, int oldShares, int newShares)
    {
        EnsurePositive(oldShares, nameof(oldShares));
        EnsurePositive(newShares, nameof(newShares));
        if (oldShares == newShares)
        {
            throw new ArgumentException($"split {oldShares}:{newShares} does not change the number of shares", nameof(newShares));
        }

        return new Transaction
        {
            Id = Guid.CreateVersion7(),
            PortfolioId = position.PortfolioId,
            Sequence = position.Sequence,
            RequestId = position.RequestId,
            Date = date,
            Kind = TransactionKind.Split,
            InstrumentId = instrumentId,
            SplitOldShares = oldShares,
            SplitNewShares = newShares,
        };
    }

    private static decimal AmountOf(decimal quantity, decimal price) =>
        Math.Round(quantity * price, MoneyDecimals, MidpointRounding.AwayFromZero);

    private static void EnsurePositive(decimal value, string name)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be positive");
        }
    }

    private static void EnsureNotNegative(decimal value, string name)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must not be negative");
        }
    }

    private static void EnsureAtMostDecimals(decimal value, int decimals, string name)
    {
        if (decimal.Round(value, decimals) != value)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must have at most {decimals} decimal places");
        }
    }
}
