namespace DataCast.Application.Common.Models;

// Raw cell values as text; parsing to numbers and dates happens during profiling.
public sealed record TabularData(IReadOnlyList<string> Headers, IReadOnlyList<string?[]> Rows)
{
    public int ColumnCount => Headers.Count;
    public int RowCount => Rows.Count;
}
