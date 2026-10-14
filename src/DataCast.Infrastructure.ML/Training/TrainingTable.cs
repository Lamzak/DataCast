using System.Globalization;
using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.ML.Profiling;
using Microsoft.ML.AutoML;
using Microsoft.ML.Data;

namespace DataCast.Infrastructure.ML.Training;

internal enum FeatureKind
{
    Numeric,
    Categorical,
    Text,
    Date
}

// One plan column and the ML.NET columns it becomes (a date becomes year, month and weekday).
internal sealed record FeatureSpec(string Column, int SourceIndex, FeatureKind Kind, string? DateFormat, string[] Names);

// Turns raw text rows into the typed, tab-separated table ML.NET trains on. Columns get internal names
// (f0, f1, ...) so any header text is safe; results are mapped back to the original names.
internal sealed class TrainingTable
{
    public const string LabelName = "Label";

    private static readonly HashSet<string> TrueValues = new(StringComparer.OrdinalIgnoreCase) { "true", "yes", "y", "t", "po", "1" };

    private readonly ValueParser _parser;
    private readonly int _labelIndex;
    private readonly MlTaskType _task;
    private readonly string? _negativeClass;

    private TrainingTable(ValueParser parser, MlTaskType task, int labelIndex, IReadOnlyList<FeatureSpec> features, string? positiveClass, string? negativeClass)
    {
        _parser = parser;
        _task = task;
        _labelIndex = labelIndex;
        Features = features;
        PositiveClass = positiveClass;
        _negativeClass = negativeClass;
    }

    public IReadOnlyList<FeatureSpec> Features { get; }

    public string? PositiveClass { get; }

    public static TrainingTable Create(TabularData data, FileFormat format, DatasetProfile profile, AnalysisPlan plan)
    {
        var parser = new ValueParser(format);
        var indexOf = data.Headers.Select((name, index) => (name, index)).ToDictionary(x => x.name, x => x.index);
        var columns = profile.Columns.ToDictionary(c => c.Name);

        var features = plan.FeatureColumns.Select((name, i) =>
        {
            var column = columns[name];
            var kind = column.DataType switch
            {
                ColumnDataType.Numeric => FeatureKind.Numeric,
                ColumnDataType.DateTime => FeatureKind.Date,
                ColumnDataType.Text => FeatureKind.Text,
                _ => FeatureKind.Categorical
            };
            string[] names = kind == FeatureKind.Date ? [$"f{i}_year", $"f{i}_month", $"f{i}_weekday"] : [$"f{i}"];
            return new FeatureSpec(name, indexOf[name], kind, column.Date?.Format, names);
        }).ToList();

        var labelIndex = indexOf[plan.TargetColumn];
        string? positive = null, negative = null;
        if (plan.TaskType == MlTaskType.BinaryClassification)
            (positive, negative) = ChooseClasses(data, labelIndex);

        return new TrainingTable(parser, plan.TaskType, labelIndex, features, positive, negative);
    }

    // The "yes"-like value is positive (Churn = Yes); otherwise the rarer class, which is usually the one of interest.
    private static (string Positive, string Negative) ChooseClasses(TabularData data, int labelIndex)
    {
        var counts = data.Rows
            .Select(r => r[labelIndex]?.Trim())
            .Where(v => !ValueParser.IsMissing(v))
            .GroupBy(v => v!, StringComparer.Ordinal)
            .Select(g => (Value: g.Key, Count: g.Count()))
            .OrderBy(g => g.Count)
            .ThenBy(g => g.Value, StringComparer.Ordinal)
            .Take(2)
            .ToList();

        var positive = counts.FirstOrDefault(c => TrueValues.Contains(c.Value)).Value ?? counts[0].Value;
        var negative = counts.First(c => c.Value != positive).Value;
        return (positive, negative);
    }

    public TextLoader.Column[] LoaderColumns()
    {
        var labelKind = _task switch
        {
            MlTaskType.BinaryClassification => DataKind.Boolean,
            MlTaskType.Regression => DataKind.Single,
            _ => DataKind.String
        };

        var columns = new List<TextLoader.Column> { new(LabelName, labelKind, 0) };
        foreach (var name in Features.SelectMany(f => f.Names.Select(n => (Name: n, f.Kind))))
        {
            var kind = name.Kind is FeatureKind.Numeric or FeatureKind.Date ? DataKind.Single : DataKind.String;
            columns.Add(new TextLoader.Column(name.Name, kind, columns.Count));
        }

        return columns.ToArray();
    }

    public ColumnInformation ColumnInformation()
    {
        var info = new ColumnInformation { LabelColumnName = LabelName };
        foreach (var feature in Features)
        {
            var target = feature.Kind switch
            {
                FeatureKind.Categorical => info.CategoricalColumnNames,
                FeatureKind.Text => info.TextColumnNames,
                _ => info.NumericColumnNames
            };
            foreach (var name in feature.Names)
                target.Add(name);
        }

        return info;
    }

    // Normalized label text, or null when the row cannot be used for training.
    public string? Label(string?[] row)
    {
        var raw = row[_labelIndex];
        if (ValueParser.IsMissing(raw))
            return null;

        var value = raw!.Trim();
        return _task switch
        {
            MlTaskType.BinaryClassification when value == PositiveClass => "true",
            MlTaskType.BinaryClassification when value == _negativeClass => "false",
            MlTaskType.BinaryClassification => null,
            MlTaskType.Regression => _parser.TryParseNumber(value, out var number) ? number.ToString("R", CultureInfo.InvariantCulture) : null,
            _ => value
        };
    }

    // Rows must all have a label (see Label).
    public string ToTsv(IEnumerable<string?[]> rows)
    {
        var builder = new StringBuilder();
        builder.Append(LabelName);
        foreach (var name in Features.SelectMany(f => f.Names))
            builder.Append('\t').Append(name);
        builder.Append('\n');

        foreach (var row in rows)
        {
            builder.Append(Label(row));
            foreach (var feature in Features)
                AppendFeature(builder, feature, row[feature.SourceIndex]);
            builder.Append('\n');
        }

        return builder.ToString();
    }

    private void AppendFeature(StringBuilder builder, FeatureSpec feature, string? raw)
    {
        var missing = ValueParser.IsMissing(raw);
        var value = raw?.Trim() ?? string.Empty;

        switch (feature.Kind)
        {
            case FeatureKind.Numeric:
                builder.Append('\t');
                if (!missing && _parser.TryParseNumber(value, out var number))
                    builder.Append(number.ToString("R", CultureInfo.InvariantCulture));
                break;

            case FeatureKind.Date:
                // Empty cells load as missing (NaN) and are filled in by AutoML.
                if (!missing && ValueParser.TryParseDate(value, feature.DateFormat!, out var date))
                    builder.Append('\t').Append(date.Year).Append('\t').Append(date.Month).Append('\t').Append((int)date.DayOfWeek);
                else
                    builder.Append("\t\t\t");
                break;

            default:
                builder.Append('\t');
                if (!missing)
                    builder.Append(Sanitize(value));
                break;
        }
    }

    private static string Sanitize(string value) =>
        value.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ').Replace('"', '\'');
}
