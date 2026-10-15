namespace DataCast.Application.Common.Paging;

// What a grid asks for: one page, optionally searched, sorted and filtered. Sort and filter keys come from the
// entity's ListDefinition; unknown keys are ignored.
public sealed record PageRequest
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    // 1-based.
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
    public string? Search { get; init; }
    public string? SortBy { get; init; }
    public bool Descending { get; init; }

    // Filter key to the value to match, e.g. "status" -> "Completed".
    public IReadOnlyDictionary<string, string> Filters { get; init; } = new Dictionary<string, string>();
}

// One page of items, the total across all pages, and per filter the values present in the searched data.
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyDictionary<string, IReadOnlyList<string>> FilterOptions);
