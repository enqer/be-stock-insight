using StockInsight.Domain.Aggregates.Common;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Aggregates.Portfolios.Models;

namespace StockInsight.Domain.Aggregates.Portfolios;

public sealed class Portfolio : AuditableEntity, IAggregateRoot
{
    public const int MaxNameLength = 128;

    private readonly List<Transaction> _transactions = [];

    private Portfolio()
    {
    }

    public Guid Id { get; private init; }
    public string Name { get; private set; } = string.Empty;
    public Guid OwnerId { get; private init; }

    public IReadOnlyCollection<Transaction> Transactions => [.. Active];

    private IEnumerable<Transaction> Active => _transactions.Where(x => x.DeletedAt is null);

    public static Portfolio Create(string name, Guid ownerId) =>
        new() { Id = Guid.CreateVersion7(), Name = ValidName(name), OwnerId = ownerId };

    public void Rename(string name) => Name = ValidName(name);

    public PortfolioHoldings Holdings() => Replay(Active);

    public PortfolioHoldings HoldingsOn(DateOnly day) => Replay(Active.Where(x => x.Date <= day));

    public IReadOnlyDictionary<Guid, decimal> CostBasis() => ReplayCosts().CostByInstrument;

    public decimal NetDeposits() => Active.Sum(x => x.NetDeposit);

    public PortfolioValuation ValueAt(IReadOnlyDictionary<Guid, decimal> closeByInstrument)
    {
        var holdings = Holdings();
        var costBasis = CostBasis();
        return new PortfolioValuation(
            holdings.Cash,
            NetDeposits(),
            [
                .. holdings.Positions.Select(x =>
                {
                    decimal? close = closeByInstrument.TryGetValue(x.Key, out var known) ? known : null;
                    return new PositionValuation(x.Key, x.Value, RoundedToMoney(costBasis[x.Key]), close, close is { } knownClose ? RoundedToMoney(knownClose * x.Value) : null);
                }),
            ]);
    }

    public IReadOnlyDictionary<Guid, decimal> CostOfSharesSold() => ReplayCosts().CostBySale;

    private (IReadOnlyDictionary<Guid, decimal> CostByInstrument, IReadOnlyDictionary<Guid, decimal> CostBySale) ReplayCosts()
    {
        var quantities = new Dictionary<Guid, decimal>();
        var costs = new Dictionary<Guid, decimal>();
        var costBySale = new Dictionary<Guid, decimal>();
        var positionChangesSplitsThenBuysThenSellsWithinDay = Active
            .Where(x => x.Kind is TransactionKind.Buy or TransactionKind.Sell or TransactionKind.Split)
            .OrderBy(x => x.Date)
            .ThenBy(x => x.Kind != TransactionKind.Split)
            .ThenBy(x => x.Kind == TransactionKind.Sell)
            .ThenBy(x => x.Sequence);
        foreach (var transaction in positionChangesSplitsThenBuysThenSellsWithinDay)
        {
            var instrument = transaction.InstrumentId!.Value;
            var held = quantities.GetValueOrDefault(instrument);
            var heldAfter = transaction.QuantityAfter(held);
            var cost = costs.GetValueOrDefault(instrument);
            quantities[instrument] = heldAfter;
            costs[instrument] = transaction.Kind switch
            {
                TransactionKind.Buy => cost + transaction.Amount + transaction.Fee,
                TransactionKind.Sell => heldAfter == 0 ? 0m : cost * heldAfter / held,
                _ => cost,
            };
            if (transaction.Kind == TransactionKind.Sell)
            {
                costBySale[transaction.Id] = cost - costs[instrument];
            }
        }

        return (quantities.Where(x => x.Value > 0).ToDictionary(x => x.Key, x => costs[x.Key]), costBySale);
    }

    public void Deposit(DateOnly date, decimal amount, Guid? requestId = null) =>
        Add(Transaction.CashFlow(NextPosition(requestId), date, TransactionKind.Deposit, amount));

    public void Withdraw(DateOnly date, decimal amount, Guid? requestId = null) =>
        Add(Transaction.CashFlow(NextPosition(requestId), date, TransactionKind.Withdrawal, amount));

    public void Buy(DateOnly date, Guid instrumentId, decimal quantity, decimal price, decimal fee, Guid? requestId = null) =>
        Add(Transaction.Trade(NextPosition(requestId), date, TransactionKind.Buy, instrumentId, quantity, price, fee));

    public void Sell(DateOnly date, Guid instrumentId, decimal quantity, decimal price, decimal fee, Guid? requestId = null) =>
        Add(Transaction.Trade(NextPosition(requestId), date, TransactionKind.Sell, instrumentId, quantity, price, fee));

    public void ReceiveDividend(DateOnly date, Guid instrumentId, decimal amount, Guid? requestId = null) =>
        Add(Transaction.Dividend(NextPosition(requestId), date, instrumentId, amount));

    public void SplitShares(DateOnly date, Guid instrumentId, int oldShares, int newShares, Guid? requestId = null) =>
        Add(Transaction.Split(NextPosition(requestId), date, instrumentId, oldShares, newShares));

    public void DeleteTransaction(Guid transactionId)
    {
        var transaction = Active.SingleOrDefault(x => x.Id == transactionId)
            ?? throw new InvalidOperationException($"no transaction {transactionId} in portfolio {Id}");
        EnsureHistoryStaysValid(Active.Where(x => x != transaction));
        _transactions.Remove(transaction);
    }

    private static decimal RoundedToMoney(decimal amount) => Math.Round(amount, Transaction.MoneyDecimals, MidpointRounding.AwayFromZero);

    private static string ValidName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmedName = name.Trim();
        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentOutOfRangeException(nameof(name), trimmedName.Length, $"name must have at most {MaxNameLength} characters");
        }

        return trimmedName;
    }

    private LedgerPosition NextPosition(Guid? requestId) =>
        new(Id, _transactions.Count == 0 ? 1 : _transactions.Max(x => x.Sequence) + 1, requestId);

    private void Add(Transaction transaction)
    {
        if (transaction.RequestId is { } requestId && _transactions.Any(x => x.RequestId == requestId))
        {
            return;
        }

        EnsureHistoryStaysValid([.. Active, transaction]);
        _transactions.Add(transaction);
    }

    private static void EnsureHistoryStaysValid(IEnumerable<Transaction> history) => Replay(history);

    private static PortfolioHoldings Replay(IEnumerable<Transaction> transactions)
    {
        var cash = 0m;
        var positionsInOpeningOrder = new OrderedDictionary<Guid, decimal>();
        var transactionsByDaySplitsFirst = transactions
            .OrderBy(x => x.Date)
            .ThenBy(x => x.Kind != TransactionKind.Split)
            .ThenBy(x => x.Sequence)
            .GroupBy(x => x.Date);
        foreach (var day in transactionsByDaySplitsFirst)
        {
            foreach (var transaction in day)
            {
                cash += transaction.CashChange;
                if (transaction.InstrumentId is { } instrument && transaction.Kind != TransactionKind.Dividend)
                {
                    positionsInOpeningOrder[instrument] = transaction.QuantityAfter(positionsInOpeningOrder.GetValueOrDefault(instrument));
                }
            }

            EnsureCashNotNegative(cash, day.Key);
            EnsurePositionsNotNegative(positionsInOpeningOrder, day.Key);
            RemoveClosedPositions(positionsInOpeningOrder);
        }

        return new PortfolioHoldings(cash, positionsInOpeningOrder);
    }

    private static void EnsureCashNotNegative(decimal cash, DateOnly day)
    {
        if (cash < 0)
        {
            throw new InvalidOperationException($"cash would fall below zero on {day:yyyy-MM-dd}");
        }
    }

    private static void EnsurePositionsNotNegative(OrderedDictionary<Guid, decimal> positions, DateOnly day)
    {
        foreach (var (instrument, quantity) in positions)
        {
            if (quantity < 0)
            {
                throw new InvalidOperationException($"position in instrument {instrument} would fall below zero on {day:yyyy-MM-dd}");
            }
        }
    }

    private static void RemoveClosedPositions(OrderedDictionary<Guid, decimal> positions)
    {
        var closed = positions.Where(x => x.Value == 0).Select(x => x.Key).ToList();
        foreach (var instrument in closed)
        {
            positions.Remove(instrument);
        }
    }
}
