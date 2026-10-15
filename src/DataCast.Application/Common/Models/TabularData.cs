namespace DataCast.Application.Common.Models;

// Raw cell values as text; parsing to numbers and dates happens during profiling.
public sealed record TabularData(IReadOnlyList<string> Headers, IReadOnlyList<string?[]> Rows)
{
    // The title rows above the table, read again on every load so files uploaded before titles were kept have it too.
    public string? Title { get; init; }

    public int ColumnCount => Headers.Count;
    public int RowCount => Rows.Count;
}
