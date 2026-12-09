using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace FleetOS.Infrastructure.Persistence;

internal sealed partial class RecordRelationshipChecks
{
    private const string DeletedProperty = nameof(BaseEntity<Guid>.IsDeleted);
    private const string IdProperty = nameof(BaseEntity<Guid>.Id);

    private static readonly MethodInfo FindDependentMethod = typeof(RecordRelationshipChecks)
        .GetMethod(nameof(FindDependentAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    // Calculated records are regenerated. A trip owns its booking snapshot, status history,
    // and attachment links, which stay with the trip when it is soft-deleted.
    private static readonly HashSet<Type> CalculatedRecords =
    [
        typeof(DriverScore), typeof(ExpenseForecast), typeof(FuelAnalytics),
        typeof(MaintenancePrediction), typeof(VehicleServicePrediction)
    ];

    private static readonly HashSet<Type> TripOwnedRecords =
        [typeof(TripStatusHistory), typeof(TripPricingSnapshot), typeof(TripVehicleAttachment)];

    private readonly EntityEntry[] entries;
    private readonly HashSet<RecordKey> added;
    private readonly HashSet<RecordKey> deleting;
    private readonly HashSet<RecordKey> targets;
    private readonly HashSet<RecordKey> maintenanceVehicles;

    public RecordRelationshipChecks(FleetDbContext db)
    {
        entries = db.ChangeTracker.Entries().Where(entry => entry.State is
            EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();

        added = entries.Where(entry => entry.State == EntityState.Added && entry.Entity is BaseEntity<Guid> { IsDeleted: false })
            .Select(KeyFor).ToHashSet();
        deleting = entries.Where(IsSoftDeleting).Select(KeyFor).ToHashSet();

        targets = deleting.Where(key => key.EntityType.GetReferencingForeignKeys().Any(IsProtected)).ToHashSet();
        var vehicleType = db.Model.FindEntityType(typeof(Vehicle))!;
        maintenanceVehicles = entries.Select(entry => entry.Entity switch
            {
                ServiceHistory service => new RecordKey(vehicleType, service.VehicleId),
                VehicleOdometerHistory reading => new RecordKey(vehicleType, reading.VehicleId),
                _ => null
            })
            .OfType<RecordKey>().Where(key => !added.Contains(key)).ToHashSet();
        foreach (var entry in entries.Where(entry => entry.State is EntityState.Added or EntityState.Modified &&
            entry.Entity is not BaseEntity<Guid> { IsDeleted: true }))
        {
            foreach (var relationship in entry.Metadata.GetForeignKeys().Where(IsProtected))
            {
                var property = entry.Property(relationship.Properties[0].Name);
                if (property.CurrentValue is not Guid id ||
                    (entry.State != EntityState.Added && !property.IsModified))
                    continue;

                var key = new RecordKey(relationship.PrincipalEntityType, id);
                if (deleting.Contains(key))
                    throw Conflict(key.EntityType, entry.Metadata);
                if (!added.Contains(key))
                    targets.Add(key);
            }
        }
    }

    public bool Required => targets.Count > 0 || maintenanceVehicles.Count > 0;

    public async Task ValidateAsync(FleetDbContext db, bool useAsync, CancellationToken ct)
    {
        // New links and deletes acquire the same locks in the same order. SQL Server's
        // physical foreign key cannot protect a principal that is only soft-deleted.
        // The maintenance input triggers also update the parent vehicle. Lock it before
        // odometer rows so a service insert and an odometer delete cannot invert that order.
        foreach (var target in targets.Union(maintenanceVehicles)
            .OrderBy(key => key.EntityType.Name, StringComparer.Ordinal).ThenBy(key => key.Id))
        {
            var requireLive = targets.Contains(target);
            var found = await LockRecordAsync(db, target, requireLive, useAsync, ct).ConfigureAwait(false);
            if (requireLive && !found)
                throw new RecordRelationshipConflictException(
                    $"The selected {Label(target.EntityType)} is no longer available. Reload and try again.");
        }

        foreach (var parent in deleting)
        {
            foreach (var relationship in parent.EntityType.GetReferencingForeignKeys().Where(IsProtected))
            {
                var hasDependents = (Task<bool>)FindDependentMethod.MakeGenericMethod(relationship.DeclaringEntityType.ClrType)
                    .Invoke(null, [db, relationship, parent.Id, entries, useAsync, ct])!;
                if (await hasDependents.ConfigureAwait(false))
                    throw Conflict(parent.EntityType, relationship.DeclaringEntityType);
            }
        }
    }

    private static Task<bool> LockRecordAsync(FleetDbContext db, RecordKey key, bool requireLive,
        bool useAsync, CancellationToken ct)
    {
        var entity = key.EntityType;
        var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        var sql = db.GetService<ISqlGenerationHelper>();
        var name = sql.DelimitIdentifier(table.Name, table.Schema);
        var id = sql.DelimitIdentifier(entity.FindProperty(IdProperty)!.GetColumnName(table)!);
        var deleted = sql.DelimitIdentifier(entity.FindProperty(DeletedProperty)!.GetColumnName(table)!);
        // Only delimited EF mapping identifiers enter the SQL text. Request values are parameters.
#pragma warning disable EF1002
        var row = db.Database.SqlQueryRaw<int>(
            $"SELECT 1 AS [Value] FROM {name} WITH (UPDLOCK, HOLDLOCK) WHERE {id} = @recordId AND (@requireLive = 0 OR {deleted} = 0)",
            new SqlParameter("@recordId", key.Id), new SqlParameter("@requireLive", requireLive));
#pragma warning restore EF1002
        return AnyAsync(row, useAsync, ct);
    }

    private static Task<bool> FindDependentAsync<TEntity>(FleetDbContext db, IForeignKey relationship, Guid principalId,
        EntityEntry[] changes, bool useAsync, CancellationToken ct) where TEntity : class
    {
        if (typeof(TEntity) == typeof(TripVehicleAttachment))
        {
            var removedTrips = changes.Where(entry => entry.Entity is Trip &&
                    (entry.State == EntityState.Deleted || IsSoftDeleting(entry)))
                .Select(entry => ((Trip)entry.Entity).Id);
            var removedAttachments = changes.Where(entry => entry.State == EntityState.Deleted)
                .Select(entry => entry.Entity).OfType<TripVehicleAttachment>()
                .Where(attachment => attachment.VehicleId == principalId).Select(attachment => attachment.TripId);
            var ignored = removedTrips.Concat(removedAttachments).ToArray();
            var liveAttachments = db.Set<TripVehicleAttachment>().Where(attachment =>
                attachment.VehicleId == principalId && !ignored.Contains(attachment.TripId) &&
                db.Trips.Any(trip => trip.Id == attachment.TripId));
            return AnyAsync(liveAttachments, useAsync, ct);
        }

        var reference = relationship.Properties[0];
        var row = Expression.Parameter(typeof(TEntity), "row");
        var value = Expression.Call(typeof(EF), nameof(EF.Property), [reference.ClrType], row, Expression.Constant(reference.Name));
        Expression<Func<Guid>> key = () => principalId;
        var matches = Expression.Lambda<Func<TEntity, bool>>(
            Expression.Equal(value, Expression.Convert(key.Body, reference.ClrType)), row);
        var dependents = db.Set<TEntity>().Where(matches);

        if (relationship.DeclaringEntityType.FindPrimaryKey()?.Properties is [{ ClrType: var keyType } primaryKey] &&
            keyType == typeof(Guid))
        {
            var ignored = changes.Where(entry => entry.Metadata == relationship.DeclaringEntityType &&
                    (entry.State == EntityState.Deleted || IsSoftDeleting(entry) ||
                        (entry.State == EntityState.Modified && entry.Property(reference.Name).IsModified &&
                            !Equals(entry.Property(reference.Name).CurrentValue, principalId))))
                .Select(entry => (Guid)entry.Property(primaryKey.Name).CurrentValue!).ToArray();
            if (ignored.Length > 0)
                dependents = dependents.Where(dependent => !ignored.Contains(EF.Property<Guid>(dependent, primaryKey.Name)));
        }

        return AnyAsync(dependents, useAsync, ct);
    }

    private static Task<bool> AnyAsync<T>(IQueryable<T> query, bool useAsync, CancellationToken ct) =>
        useAsync ? query.AnyAsync(ct) : Task.FromResult(query.Any());

    private static bool IsProtected(IForeignKey relationship) =>
        typeof(BaseEntity<Guid>).IsAssignableFrom(relationship.PrincipalEntityType.ClrType) &&
        relationship.PrincipalKey.Properties is [{ Name: IdProperty }] &&
        relationship.Properties.Count == 1 &&
        !CalculatedRecords.Contains(relationship.DeclaringEntityType.ClrType) &&
        (relationship.PrincipalEntityType.ClrType != typeof(Trip) ||
            !TripOwnedRecords.Contains(relationship.DeclaringEntityType.ClrType));

    private static bool IsSoftDeleting(EntityEntry entry) =>
        entry.State == EntityState.Modified &&
        entry.Entity is BaseEntity<Guid> { IsDeleted: true } &&
        entry.Property(DeletedProperty).OriginalValue is false;

    private static RecordKey KeyFor(EntityEntry entry) => new(entry.Metadata, ((BaseEntity<Guid>)entry.Entity).Id);

    private static RecordRelationshipConflictException Conflict(IEntityType principal, IEntityType dependent) =>
        new($"Cannot delete this {Label(principal)} because it is linked to {Label(dependent)} records.");

    private static string Label(IEntityType entity) =>
        RecordNameBoundaries().Replace(entity.ClrType.Name, " ").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex RecordNameBoundaries();

    private sealed record RecordKey(IEntityType EntityType, Guid Id);
}
