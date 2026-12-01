using System.ComponentModel.DataAnnotations;
using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.API.Controllers.Billings;

[ApiController]
[Authorize(Policy = FleetPermissions.Billing)]
[Route("api/billing-lookups")]
public sealed class BillingLookupsController(FleetDbContext db) : ControllerBase
{
    [HttpGet("{resource}")]
    public async Task<IActionResult> List(
        string resource, [StringLength(100)] string? search,
        int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Clamp(pageNumber, 1, int.MaxValue / 20);
        const int pageSize = 20;
        var term = search?.Trim();
        var options = resource switch
        {
            "customers" => db.Customers.AsNoTracking().Select(customer => new { customer.Id, Label = customer.CustomerName }),
            "vehicles" => db.Vehicles.AsNoTracking().Select(vehicle => new { vehicle.Id, Label = vehicle.VehicleNumber }),
            "trucks" => db.Vehicles.AsNoTracking()
                .Where(vehicle => vehicle.VehicleType == VehicleTypeEnum.Truck || vehicle.VehicleType == VehicleTypeEnum.Trailer ||
                    vehicle.VehicleType == VehicleTypeEnum.Container)
                .Select(vehicle => new { vehicle.Id, Label = vehicle.VehicleNumber }),
            "trips" => db.Trips.AsNoTracking().Select(trip => new { trip.Id, Label = trip.TripNumber }),
            "completed-trips" => db.Trips.AsNoTracking().Where(trip => trip.TripStatus == TripStatusEnum.Completed)
                .Select(trip => new { trip.Id, Label = trip.TripNumber }),
            _ => null
        };
        if (options is null)
            return NotFound();

        if (!string.IsNullOrEmpty(term))
            options = options.Where(option => option.Label.Contains(term));

        var items = await options.OrderBy(option => option.Label).ThenBy(option => option.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize + 1).ToListAsync(cancellationToken);
        return Ok(new { items = items.Take(pageSize), hasNext = items.Count > pageSize });
    }

}
