using FleetOS.Application.Common.Pagination;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal static class RepositoryPagination
{
    public static async Task<PagedResult<TEntity>> ToPageAsync<TEntity>(
        this IOrderedQueryable<TEntity> query,
        PagedRequest request,
        CancellationToken cancellationToken)
    {
        var totalRecords = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TEntity>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }
}
