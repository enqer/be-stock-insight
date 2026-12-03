using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using StockInsight.Infrastructure.Macro.Models;

namespace StockInsight.Infrastructure.Macro;

public static class MacroIndicatorDescriptions
{
    private const string ResourceName = "macro-indicators.csv";

    public static IReadOnlyList<MacroIndicatorDescription> Load()
    {
        using var stream = typeof(MacroIndicatorDescriptions).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"embedded resource {ResourceName} is missing");
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = ";",
            TrimOptions = TrimOptions.Trim,
            PrepareHeaderForMatch = x => x.Header.ToLowerInvariant(),
        });

        ReadEmptyTextAsMissing(csv);
        return csv.GetRecords<MacroIndicatorDescription>().ToList();
    }

    private static void ReadEmptyTextAsMissing(CsvReader csv) =>
        csv.Context.TypeConverterOptionsCache.GetOptions<string>().NullValues.Add(string.Empty);
}
