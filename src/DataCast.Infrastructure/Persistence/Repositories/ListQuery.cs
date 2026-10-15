using System.Linq.Expressions;
using System.Reflection;
using DataCast.Application.Common.Paging;
using DataCast.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace DataCast.Infrastructure.Persistence.Repositories;

// Turns a ListDefinition and a PageRequest into SQL: search with ILIKE, exact-match filters, a whitelisted sort
// (then Id, so pages are stable) and filter options read from the data.
internal static class ListQuery
{
    private const int MaxFilterOptions = 50;

    private static readonly MethodInfo ILike = typeof(NpgsqlDbFunctionsExtensions)
        .GetMethod(nameof(NpgsqlDbFunctionsExtensions.ILike), [typeof(DbFunctions), typeof(string), typeof(string)])!;

    private static readonly MethodInfo OrderBy = QueryableMethod(nameof(Queryable.OrderBy));
    private static readonly MethodInfo OrderByDescending = QueryableMethod(nameof(Queryable.OrderByDescending));

    private static readonly MethodInfo DistinctValuesMethod =
        typeof(ListQuery).GetMethod(nameof(DistinctValuesAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static IQueryable<T> Search<T>(this IQueryable<T> query, ListDefinition<T> definition, string? search)
    {
        var term = search?.Trim();
        if (string.IsNullOrEmpty(term) || definition.Search.Count == 0)
            return query;

        // Captured in a closure so EF sends the pattern as a parameter; % and _ in the term are matched literally.
        var holder = new { Pattern = $"%{term.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%" };
        var pattern = Expression.Property(Expression.Constant(holder), nameof(holder.Pattern));
        var parameter = Expression.Parameter(typeof(T), "e");

        var match = definition.Search
            .Select(field => ReplacingExpressionVisitor.Replace(field.Parameters[0], parameter, field.Body))
            .Select(body => (Expression)Expression.AndAlso(
                Expression.NotEqual(body, Expression.Constant(null, typeof(string))),
                Expression.Call(ILike, Expression.Constant(EF.Functions), body, pattern)))
            .Aggregate(Expression.OrElse);

        return query.Where(Expression.Lambda<Func<T, bool>>(match, parameter));
    }

    public static IQueryable<T> Filter<T>(this IQueryable<T> query, ListDefinition<T> definition, IReadOnlyDictionary<string, string> filters)
    {
        foreach (var (key, value) in filters)
        {
            if (string.IsNullOrWhiteSpace(value) || !definition.Filters.TryGetValue(key, out var selector)
                || !TryParse(value, selector.ReturnType, out var parsed))
                continue;

            var body = Expression.Equal(selector.Body, Expression.Constant(parsed, selector.ReturnType));
            query = query.Where(Expression.Lambda<Func<T, bool>>(body, selector.Parameters));
        }
        return query;
    }

    public static IQueryable<T> Sort<T>(this IQueryable<T> query, ListDefinition<T> definition, string? sortBy, bool descending)
        where T : BaseEntity
    {
        if (sortBy is null || !definition.Sorts.TryGetValue(sortBy, out var selector))
        {
            selector = definition.Sorts[definition.DefaultSort];
            descending = definition.DefaultDescending;
        }

        var method = (descending ? OrderByDescending : OrderBy).MakeGenericMethod(typeof(T), selector.ReturnType);
        var ordered = (IOrderedQueryable<T>)method.Invoke(null, [query, selector])!;
        return ordered.ThenBy(e => e.Id);
    }

    // The distinct values of each filter column in the (searched) set, as text, sorted.
    public static async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> FilterOptionsAsync<T>(
        this IQueryable<T> query, ListDefinition<T> definition, CancellationToken cancellationToken)
    {
        var options = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var (key, selector) in definition.Filters)
        {
            var task = (Task<List<string>>)DistinctValuesMethod.MakeGenericMethod(typeof(T), selector.ReturnType)
                .Invoke(null, [query, selector, cancellationToken])!;
            options[key] = await task;
        }
        return options;
    }

    private static async Task<List<string>> DistinctValuesAsync<T, TKey>(
        IQueryable<T> query, Expression<Func<T, TKey>> selector, CancellationToken cancellationToken)
    {
        var values = await query.Select(selector).Distinct().Take(MaxFilterOptions).ToListAsync(cancellationToken);
        return values.Where(v => v is not null).Select(v => v!.ToString()!).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static bool TryParse(string value, Type type, out object? parsed)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        parsed = null;
        if (target == typeof(string))
            parsed = value;
        else if (target.IsEnum && Enum.TryParse(target, value, ignoreCase: true, out var enumValue))
            parsed = enumValue;
        else if (target == typeof(Guid) && Guid.TryParse(value, out var guid))
            parsed = guid;
        else if (target == typeof(bool) && bool.TryParse(value, out var flag))
            parsed = flag;
        else if (target == typeof(int) && int.TryParse(value, out var number))
            parsed = number;
        return parsed is not null;
    }

    private static MethodInfo QueryableMethod(string name) =>
        typeof(Queryable).GetMethods().Single(m => m.Name == name && m.GetParameters().Length == 2);
}
