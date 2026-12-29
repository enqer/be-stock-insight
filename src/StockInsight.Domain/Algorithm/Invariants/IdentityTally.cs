using StockInsight.Domain.Algorithm.Invariants.Models;

namespace StockInsight.Domain.Algorithm.Invariants;

internal sealed class IdentityTally(string name)
{
    private readonly List<string> _examples = [];
    private int _brokenCount;
    private int _checkedCount;

    public void FailIf(bool broken, Func<string> example)
    {
        _checkedCount++;
        if (broken && ++_brokenCount <= IdentityCheck.MaxExamples)
        {
            _examples.Add(example());
        }
    }

    public IdentityResult Result() => new(name, _brokenCount, _checkedCount, _examples);
}
