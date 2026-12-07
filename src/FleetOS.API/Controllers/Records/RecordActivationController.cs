using System.ComponentModel.DataAnnotations;
using System.Data;
using FleetOS.Application.Authentication;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetRoute = FleetOS.Domain.Entities.Shared.Route;

namespace FleetOS.API.Controllers.Records;

[ApiController]
[Authorize]
[Route("api/record-activation/{resource}")]
public sealed class RecordActivationController(
    FleetDbContext db, IVehicleRepository vehicles, IAuthorizationService authorization) : ControllerBase
{
    private static readonly Dictionary<string, Resource> Resources = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vehicles"] = Resource.For<Vehicle>(),
        ["driverassignments"] = Resource.For<DriverAssignment>(),
        ["vehicleodometers"] = Resource.For<VehicleOdometerHistory>(),
        ["vehicledocuments"] = Resource.For<VehicleDocument>(),
        ["drivers"] = Resource.For<Driver>(),
        ["driverdocuments"] = Resource.For<DriverDocument>(),
        ["trips"] = Resource.For<Trip>(),
        ["fuelentries"] = Resource.For<FuelEntry>(),
        ["tripexpenses"] = Resource.For<TripExpense>(billing: true),
        ["servicehistories"] = Resource.For<ServiceHistory>(),
        ["vehiclebreakdowns"] = Resource.For<VehicleBreakdown>(),
        ["customers"] = Resource.For<Customer>(),
        ["routes"] = Resource.For<FleetRoute>(),
        ["invoices"] = Resource.For<Invoice>(billing: true),
        ["payments"] = Resource.For<Payment>(billing: true),
        ["paymentallocations"] = Resource.For<PaymentAllocation>(billing: true),
        ["vehicleloans"] = Resource.For<VehicleLoan>(billing: true),
        ["emiinstallments"] = Resource.For<EMIInstallment>(billing: true)
    };

    [HttpGet]
    public async Task<IActionResult> Get(string resource, [FromQuery] Guid[] ids, CancellationToken ct)
    {
        if (!Resources.TryGetValue(resource, out var records))
            return NotFound();
        if (!await CanReadAsync(records))
            return Forbid();
        if (ids.Length > 100)
            return BadRequest(new { message = "Request the activity of up to 100 records." });

        return Ok(await records.Read(db, ids.Distinct().ToArray(), ct));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> SetActivity(string resource, Guid id, SetActivityRequest request, CancellationToken ct)
    {
        if (!Resources.TryGetValue(resource, out var records))
            return NotFound();
        if (!(await authorization.AuthorizeAsync(User, records.WritePolicy)).Succeeded ||
            !(await authorization.AuthorizeAsync(User, records.ReadPolicy)).Succeeded)
            return Forbid();

        var active = request.Active!.Value;
        var actor = User.Identity?.Name ?? "System";
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var record = await records.Find(db, id, ct);
            if (record is null)
                return NotFound(new { message = "Record not found." });

            if (record.IsActive == active)
                return NoContent();

            if (!active && record is Vehicle vehicle &&
                (vehicle.VehicleStatus == VehicleStatusEnum.OnTrip || await vehicles.HasOpenTripAsync(id, ct)))
                return Conflict(new { message = "Finish or cancel this vehicle's trips before deactivating it." });

            if (!active && record is Driver driver && (driver.DriverStatus == DriverStatusEnum.OnTrip ||
                await db.Trips.AnyAsync(row => row.DriverId == id &&
                    (row.TripStatus == TripStatusEnum.Planned || row.TripStatus == TripStatusEnum.InTransit), ct)))
                return Conflict(new { message = "Finish or cancel this driver's trips before deactivating them." });

            if (active)
                record.Activate(actor);
            else
                record.Deactivate(actor);

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "The record changed. Reload it and try again." });
        }
    }

    private async Task<bool> CanReadAsync(Resource resource) =>
        (await authorization.AuthorizeAsync(User, resource.ReadPolicy)).Succeeded ||
        (resource.AvailableToBilling &&
            (await authorization.AuthorizeAsync(User, FleetPermissions.Billing)).Succeeded);

    private sealed record Resource(
        string ReadPolicy,
        string WritePolicy,
        bool AvailableToBilling,
        Func<FleetDbContext, Guid[], CancellationToken, Task<IReadOnlyList<RecordActivity>>> Read,
        Func<FleetDbContext, Guid, CancellationToken, Task<BaseEntity<Guid>?>> Find)
    {
        public static Resource For<TEntity>(bool billing = false) where TEntity : BaseEntity<Guid> => new(
            billing ? FleetPermissions.Billing : FleetPermissions.OperationsRead,
            billing ? FleetPermissions.Billing : FleetPermissions.OperationsWrite,
            typeof(TEntity) == typeof(Vehicle) || typeof(TEntity) == typeof(Trip) || typeof(TEntity) == typeof(Customer),
            async (context, ids, ct) => await context.Set<TEntity>().AsNoTracking()
                .Where(row => ids.Contains(row.Id))
                .Select(row => new RecordActivity(row.Id, row.IsActive, true)).ToListAsync(ct),
            async (context, id, ct) => await context.Set<TEntity>().SingleOrDefaultAsync(row => row.Id == id, ct));
    }

    public sealed record RecordActivity(Guid Id, bool Active, bool CanChange);
    public sealed record SetActivityRequest([Required] bool? Active);
}
