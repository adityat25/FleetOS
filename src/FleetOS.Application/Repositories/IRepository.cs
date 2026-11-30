using System.Linq.Expressions;
using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Common;

namespace FleetOS.Application.Repositories;

public interface IRepository<TEntity> where TEntity : BaseEntity<Guid>
{
    Task<bool> ExistsAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default);

    Task<TEntity?> FindAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default);

    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TEntity?> GetReadOnlyByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TEntity> GetRequiredByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<TEntity>> ListAsync(CancellationToken cancellationToken = default);

    Task<List<TEntity>> ListReadOnlyAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<TEntity>> GetPageAsync<TKey>(
        PagedRequest request,
        Expression<Func<TEntity, TKey>> orderBy,
        CancellationToken cancellationToken);

    ValueTask AddAsync(TEntity entity, CancellationToken cancellationToken = default);
}
