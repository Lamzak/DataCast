using System.Linq.Expressions;

namespace DataCast.Application.Common.Paging;

// The columns of an entity a grid may search, sort and filter by, so the UI can only use these and the
// repository can translate them to SQL.
public sealed class ListDefinition<T>(string defaultSort, bool defaultDescending = true)
{
    private readonly Dictionary<string, LambdaExpression> _sorts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, LambdaExpression> _filters = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Expression<Func<T, string?>>> _search = [];

    public string DefaultSort { get; } = defaultSort;
    public bool DefaultDescending { get; } = defaultDescending;
    public IReadOnlyDictionary<string, LambdaExpression> Sorts => _sorts;
    public IReadOnlyDictionary<string, LambdaExpression> Filters => _filters;
    public IReadOnlyList<Expression<Func<T, string?>>> Search => _search;

    public ListDefinition<T> SortBy<TKey>(string key, Expression<Func<T, TKey>> selector)
    {
        _sorts[key] = selector;
        return this;
    }

    // Text columns matched case-insensitively, anywhere in the value.
    public ListDefinition<T> SearchIn(Expression<Func<T, string?>> field)
    {
        _search.Add(field);
        return this;
    }

    // Exact match on a string, enum, number, bool or Guid column; the grid offers the values found in the data.
    public ListDefinition<T> FilterBy<TKey>(string key, Expression<Func<T, TKey>> selector)
    {
        _filters[key] = selector;
        return this;
    }
}
