using System.Globalization;
using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;

namespace DataCast.Infrastructure.AI.Prompts;

// Describes a dataset to the LLM using only its profile: names, types and summary statistics, never rows.
public static class ProfilePromptFormatter
{
    private const int MaxTopValues = 3;

    public static string Format(string datasetName, DatasetProfile profile)
    {
        var text = new StringBuilder()
            .AppendLine($"Dataset \"{datasetName}\": {profile.RowCount} rows, {profile.ColumnCount} columns.")
            .AppendLine("Columns:");

        foreach (var column in profile.Columns)
            text.AppendLine("- " + Describe(column));

        return text.ToString();
    }

    private static string Describe(ColumnProfile column)
    {
        var parts = new List<string> { $"\"{column.Name}\": {TypeName(column.DataType)}" };

        if (column.IsIdentifier)
            parts.Add("identifier (unique per row)");
        if (column.IsConstant)
            parts.Add("constant");
        if (column.MissingRatio > 0)
            parts.Add($"{Number(column.MissingRatio * 100)}% missing");

        if (column.Numeric is { } n)
            parts.Add($"range {Number(n.Min)} to {Number(n.Max)}, mean {Number(n.Mean)}");
        else if (column.Date is { } d)
            parts.Add($"from {d.Min:yyyy-MM-dd} to {d.Max:yyyy-MM-dd}, {d.Frequency.ToString().ToLowerInvariant()}");
        else if (column.TopValues is { Count: > 0 } top)
            parts.Add($"{column.DistinctCount} values, most common: " +
                      string.Join(", ", top.Take(MaxTopValues).Select(v => $"{v.Value} ({v.Count})")));
        else
            parts.Add($"{column.DistinctCount} distinct values");

        return string.Join("; ", parts);
    }

    private static string TypeName(ColumnDataType type) => type switch
    {
        ColumnDataType.Numeric => "number",
        ColumnDataType.Categorical => "category",
        ColumnDataType.Boolean => "yes/no",
        ColumnDataType.DateTime => "date",
        _ => "text"
    };

    private static string Number(double value) =>
        Math.Round(value, Math.Abs(value) >= 100 ? 0 : 2).ToString(CultureInfo.InvariantCulture);
}
