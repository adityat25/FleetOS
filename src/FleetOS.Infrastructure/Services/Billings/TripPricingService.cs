using System.Data;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

public sealed class TripPricingService(FleetDbContext db, FleetCalendar calendar) : ITripPricingService
{
    public async Task<Result<Guid>> CreateAgreementAsync(CustomerRateInput input, string actor, CancellationToken ct)
    {
        if (input.EffectiveFrom < new DateOnly(1990, 1, 1) || input.EffectiveUntil <= input.EffectiveFrom ||
            input.Rate <= 0 || Math.Round(input.Rate, 2) != input.Rate || string.IsNullOrWhiteSpace(input.SourceReference))
            return Result<Guid>.Failure("Enter a positive flat rate, source reference, and valid effective period.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await db.Customers.AnyAsync(x => x.Id == input.CustomerId && x.IsActive, ct) ||
            !await db.VehicleTypes.AnyAsync(x => x.Id == input.VehicleTypeId && x.IsActive, ct) ||
            (input.RouteId.HasValue && !await db.Routes.AnyAsync(x => x.Id == input.RouteId && x.IsActive, ct)))
            return Result<Guid>.Failure("Use an active customer, vehicle type, and route when supplied.");

        var scope = db.CustomerRateAgreements.Where(x => x.CustomerId == input.CustomerId &&
            x.VehicleTypeId == input.VehicleTypeId && x.RouteId == input.RouteId);
        if (await scope.AnyAsync(x => x.IsActive &&
            (!input.EffectiveUntil.HasValue || x.EffectiveFrom < input.EffectiveUntil) &&
            (!x.EffectiveUntil.HasValue || x.EffectiveUntil > input.EffectiveFrom), ct))
            return Result<Guid>.Failure("An active rate overlaps these dates for this customer, route, and vehicle type.");

        var version = 1 + (await scope.MaxAsync(x => (int?)x.Version, ct) ?? 0);
        var agreement = new CustomerRateAgreement(input.CustomerId, input.RouteId, input.VehicleTypeId,
            input.EffectiveFrom, input.EffectiveUntil, input.Rate, input.SourceReference.Trim(), version, actor);
        db.CustomerRateAgreements.Add(agreement);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Result<Guid>.Ok(agreement.Id, "Rate agreement saved.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 1205 or 2601 or 2627 })
        {
            return Result<Guid>.Failure("A rate agreement changed. Reload and try again.");
        }
    }

    public async Task<Result> DeactivateAgreementAsync(Guid id, string actor, CancellationToken ct)
    {
        var agreement = await db.CustomerRateAgreements.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (agreement is null)
            return Result.Failure("Rate agreement not found.");
        agreement.Deactivate(actor);
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok("Rate agreement deactivated.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("The rate agreement changed. Reload and try again.");
        }
    }

    public async Task<PagedResult<CustomerRateDto>> ListAgreementsAsync(RateAgreementQuery request, CancellationToken ct)
    {
        var rates = db.CustomerRateAgreements.AsNoTracking();
        if (request.CustomerId is { } id)
            rates = rates.Where(x => x.CustomerId == id);
        if (request.ActiveOnly)
            rates = rates.Where(x => x.IsActive);

        var query = from rate in rates
                    join customer in db.Customers.IgnoreQueryFilters() on rate.CustomerId equals customer.Id
                    join type in db.VehicleTypes on rate.VehicleTypeId equals type.Id
                    join route in db.Routes.IgnoreQueryFilters() on rate.RouteId equals route.Id into routeRows
                    from route in routeRows.DefaultIfEmpty()
                    select new
                    {
                        rate.Id, rate.CustomerId, customer.CustomerName, rate.RouteId,
                        RouteCode = (string?)route.RouteCode,
                        rate.VehicleTypeId, VehicleType = type.Name, rate.EffectiveFrom, rate.EffectiveUntil,
                        rate.Rate, rate.Currency, rate.SourceReference, rate.Version, rate.IsActive
                    };
        var page = await query.OrderBy(x => x.CustomerName).ThenByDescending(x => x.EffectiveFrom).ThenBy(x => x.Id)
            .ToPageAsync(request, ct);
        return new()
        {
            Items = page.Items.Select(x => new CustomerRateDto(x.Id, x.CustomerId, x.CustomerName, x.RouteId, x.RouteCode,
                x.VehicleTypeId, x.VehicleType, x.EffectiveFrom, x.EffectiveUntil, x.Rate, x.Currency,
                x.SourceReference, x.Version, x.IsActive)).ToArray(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        };
    }

    public async Task<TripRateQuote?> QuoteAsync(Guid customerId, Guid vehicleId, Guid? routeId, DateTime bookingDate, CancellationToken ct)
    {
        var vehicleType = await db.Vehicles.Where(x => x.Id == vehicleId).Select(x => (int?)x.VehicleTypeId).SingleOrDefaultAsync(ct);
        var day = calendar.LocalDate(bookingDate);
        return await GetQuoteForTypeAsync(customerId, vehicleType, routeId, day, ct);
    }

    public Task<TripRateQuote?> GetQuoteForTypeAsync(Guid customerId, int? vehicleType, Guid? routeId,
        DateOnly bookingDate, CancellationToken ct) =>
        db.CustomerRateAgreements.AsNoTracking()
            .Where(x => x.IsActive && x.CustomerId == customerId && x.VehicleTypeId == vehicleType &&
                (x.RouteId == null || x.RouteId == routeId) && x.EffectiveFrom <= bookingDate &&
                (x.EffectiveUntil == null || x.EffectiveUntil > bookingDate))
            .OrderByDescending(x => x.RouteId != null).ThenByDescending(x => x.Version)
            .Select(x => new TripRateQuote(x.Id, x.Version, x.Rate, x.Currency, x.SourceReference)).FirstOrDefaultAsync(ct);

    public Task<TripPricingRecord?> GetBookedPriceAsync(Guid tripId, CancellationToken ct) =>
        db.TripPricingSnapshots.AsNoTracking().Where(x => x.TripId == tripId &&
                db.Trips.Any(trip => trip.Id == tripId))
            .Select(x => new TripPricingRecord(x.TripId, x.BookedFreight, x.Currency, x.BookingDate, x.AgreementId,
                x.AgreementVersion, x.SourceReference)).SingleOrDefaultAsync(ct);
}
