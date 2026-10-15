namespace DataCast.Application.Common.Models;

public enum SourceFileType
{
    Csv,
    Excel
}

// How a tabular file is read. Detected on upload; the user can correct it before profiling.
public sealed record FileFormat
{
    public SourceFileType FileType { get; init; }
    public string Delimiter { get; init; } = ",";
    public string DecimalSeparator { get; init; } = ".";
    public string? ThousandsSeparator { get; init; }
    public bool HasHeader { get; init; } = true;

    // Title rows above the table, counted after empty rows are dropped.
    public int SkipRows { get; init; }

    // Wide tables with periods across the columns are rotated so each period becomes a row.
    public bool Transpose { get; init; }

    // Text of the title rows above the table (e.g. "Prodhimi dhe konsumi i energjisë elektrike sipas MWH"): it often
    // names the topic and the unit, which the data rows do not.
    public string? Title { get; init; }

    public string Encoding { get; init; } = "utf-8";
    public string? SheetName { get; init; }
}

public sealed record FileInspection(FileFormat Format, IReadOnlyList<string> SheetNames);
