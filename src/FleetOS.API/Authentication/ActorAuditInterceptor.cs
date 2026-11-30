using FleetOS.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FleetOS.API.Authentication;

internal sealed class ActorAuditInterceptor(IHttpContextAccessor accessor) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        StampActor(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        StampActor(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void StampActor(DbContext? db)
    {
        if (db is null || accessor.HttpContext?.User.TryGetStaffId(out var id) != true)
            return;

        var actor = id.ToString();
        foreach (var entry in db.ChangeTracker.Entries<BaseEntity<Guid>>())
        {
            if (entry.State == EntityState.Added)
                entry.Property(entity => entity.CreatedBy).CurrentValue = actor;
            if (entry.State == EntityState.Modified)
                entry.Entity.SetUpdated(actor);
        }
    }
}
