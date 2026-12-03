using System.Globalization;

namespace StockInsight.Tests.Shared;

internal sealed class StockWatchFileBuilder
{
    public const string PeriodHeader = "Dane / Okres";
    public const string PublicationDate = "Data raportu";
    public const string TotalAssets = "Suma bilansowa";

    private static readonly string[] _numericLabels =
    [
        "Przychody", "Zysk brutto na sprzedaży", "Koszty sprzedaży", "Koszty ogólnego zarządu", "Zysk ze sprzedaży",
        "Pozostałe przychody operacyjne", "Pozostałe koszty operacyjne", "Zysk operacyjny", "Przychody Finansowe",
        "Koszty finansowe", "Zysk brutto", "Zysk z działalności zaniechanej", "Zysk netto", "EBITDA",
        "Przepływy operacyjne", "Amortyzacja", "Przepływy inwestycyjne", "Capex", "Przepływy finansowe", "Leasingi",
        "Dywidenda", "Przepływy razem", "Aktywa trwałe", "Aktywa obrotowe", "Zapasy", "Należności handlowe",
        "Pozostałe aktywa obrotowe", "Inwestycje krótkoterminowe", "w tym gotówka", TotalAssets, "Kapitał własny",
        "Udziały niekontrolujące", "Zobowiązania długoterminowe", "Kredyty i pożyczki", "Z tytułu leasingu",
        "Z tytułu dostaw i usług", "Z tytułu emisji papierów wartościowych", "Inne zobowiązania długoterminowe",
        "Zobowiązania krótkoterminowe", "Kredyty i pożyczki", "Z tytułu leasingu", "Z tytułu dostaw i usług",
        "Z tytułu emisji papierów wartościowych", "Inne zobowiazania krótkoterminowe", "Liczba akcji",
        "Kapitał podstawowy", "Emisja akcji",
    ];

    private readonly List<(string Label, List<string> Cells)> _rows = [];

    public static StockWatchFileBuilder Complete(int periods = 20)
    {
        var builder = new StockWatchFileBuilder();
        builder._rows.Add((PeriodHeader, [.. Enumerable.Range(0, periods).Select(PeriodLabel)]));
        foreach (var label in _numericLabels)
        {
            builder._rows.Add((label, [.. Enumerable.Repeat("10", periods)]));
        }

        builder._rows.Add((PublicationDate, [.. Enumerable.Range(0, periods).Select(PublicationDateOf)]));
        return builder;
    }

    private static string PeriodLabel(int index) =>
        string.Create(CultureInfo.InvariantCulture, $"Q{index % 4 + 1} {2015 + index / 4}");

    public StockWatchFileBuilder Set(string label, int occurrence, params string[] cells)
    {
        var row = Find(label, occurrence);
        for (var i = 0; i < cells.Length; i++)
        {
            row.Cells[i] = cells[i];
        }

        return this;
    }

    public StockWatchFileBuilder Remove(string label, int occurrence = 0)
    {
        _rows.Remove(Find(label, occurrence));
        return this;
    }

    public string Build() =>
        string.Join("\n", _rows.Select(x => x.Label + "\t" + string.Join("\t", x.Cells))) + "\n";

    private (string Label, List<string> Cells) Find(string label, int occurrence) =>
        _rows.Where(x => x.Label == label).ElementAt(occurrence);

    private static string PublicationDateOf(int index) =>
        new DateOnly(2015, 5, 15).AddMonths(3 * index).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}
