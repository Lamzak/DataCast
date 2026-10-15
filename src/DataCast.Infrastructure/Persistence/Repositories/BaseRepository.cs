using System.Linq.Expressions;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Paging;
using DataCast.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace DataCast.Infrastructure.Persistence.Repositories;

// A fresh DbContext per call, since Blazor Server scopes live for the whole circuit.
internal class BaseRepository<T>(IDbContextFactory<AppDbContext> contextFactory) : IBaseRepository<T>
    where T : BaseEntity
{
    protected IDbContextFactory<AppDbContext> ContextFactory { get; } = contextFactory;

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Set<T>().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<TResult?> FirstOrDefaultAsync<TResult>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TResult>> selector,
        CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Set<T>().AsNoTracking().Where(predicate).Select(selector).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<TResult>> ListAsync<TResult>(
        Expression<Func<T, TResult>> selector,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        CancellationToken cancellationToken = default,
        int? take = null)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);

        IQueryable<T> query = context.Set<T>().AsNoTracking();
        if (predicate is not null)
            query = query.Where(predicate);
        if (orderBy is not null)
            query = orderBy(query);
        if (take is not null)
            query = query.Take(take.Value);

        return await query.Select(selector).ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<TResult>> PageAsync<TResult>(
        PageRequest request,
        ListDefinition<T> definition,
        Expression<Func<T, TResult>> selector,
        Expression<Func<T, bool>>? predicate = null,
        CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);

        IQueryable<T> query = context.Set<T>().AsNoTracking();
        if (predicate is not null)
            query = query.Where(predicate);
        query = query.Search(definition, request.Search);

        // Options before the filters, so choosing one status still lists the others.
        var options = await query.FilterOptionsAsync(definition, cancellationToken);
        query = query.Filter(definition, request.Filters);

        var total = await query.CountAsync(cancellationToken);
        var pageSize = Math.Clamp(request.PageSize, 1, PageRequest.MaxPageSize);
        var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(request.Page, 1, lastPage);

        var items = await query
            .Sort(definition, request.SortBy, request.Descending)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(selector)
            .ToListAsync(cancellationToken);

        return new PagedResult<TResult>(items, total, page, pageSize, options);
    }

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Set<T>().AsNoTracking().AnyAsync(predicate, cancellationToken);
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        var query = context.Set<T>().AsNoTracking();
        return predicate is null
            ? await query.CountAsync(cancellationToken)
            : await query.CountAsync(predicate, cancellationToken);
    }

    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        context.Set<T>().Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        context.Set<T>().AddRange(entities);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        context.Set<T>().Update(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var context = await ContextFactory.CreateDbContextAsync(cancellationToken);
        var deleted = await context.Set<T>().Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }
}
