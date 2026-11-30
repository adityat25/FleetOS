using System.Linq.Expressions;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Common;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Repositories;

internal class EfRepository<TEntity>(FleetDbContext context) : IRepository<TEntity>
    where TEntity : BaseEntity<Guid>
{
    protected DbSet<TEntity> Entities { get; } = context.Set<TEntity>();

    public Task<bool> ExistsAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default) =>
        Entities.AnyAsync(predicate, cancellationToken);

    public Task<int> CountAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default) =>
        Entities.CountAsync(predicate, cancellationToken);

    public Task<TEntity?> FindAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default) =>
        Entities.FirstOrDefaultAsync(predicate, cancellationToken);

    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        FindAsync(entity => entity.Id == id, cancellationToken);

    public Task<TEntity?> GetReadOnlyByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Entities.AsNoTracking().FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public Task<TEntity> GetRequiredByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Entities.FirstAsync(entity => entity.Id == id, cancellationToken);

    public Task<List<TEntity>> ListAsync(CancellationToken cancellationToken = default) =>
        Entities.ToListAsync(cancellationToken);

    public Task<List<TEntity>> ListReadOnlyAsync(CancellationToken cancellationToken = default) =>
        Entities.AsNoTracking().ToListAsync(cancellationToken);

    public Task<PagedResult<TEntity>> GetPageAsync<TKey>(
        PagedRequest request,
        Expression<Func<TEntity, TKey>> orderBy,
        CancellationToken cancellationToken) =>
        Entities.AsNoTracking().OrderBy(orderBy).ToPageAsync(request, cancellationToken);

    public async ValueTask AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await Entities.AddAsync(entity, cancellationToken);
    }
}
