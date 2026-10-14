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
    public string Encoding { get; init; } = "utf-8";
    public string? SheetName { get; init; }
}

public sealed record FileInspection(FileFormat Format, IReadOnlyList<string> SheetNames);
