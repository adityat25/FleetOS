using FleetOS.Application.Features.Dashboard.DTOs;
using FleetOS.Application.Features.Dashboard.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Dashboard;

public sealed class DashboardService
    : IDashboardService
{
    private readonly FleetDbContext _context;

    public DashboardService(
        FleetDbContext context)
    {
        _context = context;
    }

    public async Task<Result<DashboardSummaryDto>>
    GetSummaryAsync(
        CancellationToken cancellationToken)
    {
        var dto =
            new DashboardSummaryDto
            {
                Fleet =
                    new DashboardFleetSummaryDto
                    {
                        TotalTrucks =
                            await _context.Trucks
                                .CountAsync(
                                    x => !x.IsDeleted,
                                    cancellationToken),

                        AvailableTrucks =
                            await _context.Trucks
                                .CountAsync(
                                    x =>
                                        x.TruckStatus ==
                                        TruckStatusEnum.Available,
                                    cancellationToken),

                        TrucksOnTrip =
                            await _context.Trucks
                                .CountAsync(
                                    x =>
                                        x.TruckStatus ==
                                        TruckStatusEnum.OnTrip,
                                    cancellationToken),

                        BreakdownTrucks =
                            await _context.Trucks
                                .CountAsync(
                                    x =>
                                        x.TruckStatus ==
                                        TruckStatusEnum.Breakdown,
                                    cancellationToken)
                    },

                Drivers =
                    new DashboardDriverSummaryDto
                    {
                        TotalDrivers =
                            await _context.Drivers
                                .CountAsync(
                                    x => !x.IsDeleted,
                                    cancellationToken),

                        AvailableDrivers =
                            await _context.Drivers
                                .CountAsync(
                                    x =>
                                        x.DriverStatus ==
                                        DriverStatusEnum.Available,
                                    cancellationToken),

                        DriversOnTrip =
                            await _context.Drivers
                                .CountAsync(
                                    x =>
                                        x.DriverStatus ==
                                        DriverStatusEnum.OnTrip,
                                    cancellationToken)
                    },

                Trips =
                    new DashboardTripSummaryDto
                    {
                        TripsThisMonth =
                        await _context.Trips
                            .CountAsync(
                                x =>
                                    x.BookingDate.Month ==
                                        DateTime.UtcNow.Month
                                    &&
                                    x.BookingDate.Year ==
                                        DateTime.UtcNow.Year,
                                cancellationToken)
                    }
            };

        return Result<DashboardSummaryDto>
            .Ok(dto);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardTruckStatusDto>>>
    GetTruckStatusAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _context.Trucks
                .AsNoTracking()
                .GroupBy(
                    x => x.TruckStatus)
                .Select(
                    x =>
                        new DashboardTruckStatusDto
                        {
                            Status =
                                x.Key.ToString(),

                            Count =
                                x.Count()
                        })
                .ToListAsync(
                    cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardTruckStatusDto>>
            .Ok(data);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardDriverStatusDto>>>
    GetDriverStatusAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _context.Drivers
                .AsNoTracking()
                .GroupBy(
                    x => x.DriverStatus)
                .Select(
                    x =>
                        new DashboardDriverStatusDto
                        {
                            Status =
                                x.Key.ToString(),

                            Count =
                                x.Count()
                        })
                .ToListAsync(
                    cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardDriverStatusDto>>
            .Ok(data);
    }
    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardMonthlyProfitDto>>>
    GetMonthlyProfitAsync(
        CancellationToken cancellationToken)
    {
        var revenue =
            await _context.Trips
                .AsNoTracking()
                .Where(
                    x =>
                        !x.IsDeleted &&
                        x.TripStatus ==
                        TripStatusEnum.Completed)
                .GroupBy(
                    x => new
                    {
                        x.BookingDate.Year,
                        x.BookingDate.Month
                    })
                .Select(
                    x =>
                        new DashboardMonthlyProfitDto
                        {
                            Year =
                                x.Key.Year,

                            Month =
                                x.Key.Month,

                            Revenue =
                                x.Sum(
                                    y =>
                                        y.FreightAmount),

                            Expense =
                                x.Sum(
                                    y =>
                                        y.TotalExpense),

                            Profit =
                                x.Sum(
                                    y =>
                                        y.NetProfit)
                        })
                .OrderBy(
                    x => x.Year)
                .ThenBy(
                    x => x.Month)
                .ToListAsync(
                    cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardMonthlyProfitDto>>
            .Ok(revenue);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardRevenueChartDto>>>
    GetRevenueChartAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _context.Trips
                .AsNoTracking()
                .Where(
                    x =>
                        !x.IsDeleted &&
                        x.TripStatus ==
                        TripStatusEnum.Completed)
                .GroupBy(
                    x => new
                    {
                        x.BookingDate.Year,
                        x.BookingDate.Month
                    })
                .Select(
                    x =>
                        new DashboardRevenueChartDto
                        {
                            Month =
                                $"{x.Key.Month:D2}/{x.Key.Year}",

                            Amount =
                                x.Sum(
                                    y =>
                                        y.FreightAmount)
                        })
                .OrderBy(
                    x => x.Month)
                .ToListAsync(
                    cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardRevenueChartDto>>
            .Ok(data);
    }

    public async Task<
    Result<
        IReadOnlyCollection<
            DashboardRecentTripDto>>>
    GetRecentTripsAsync(
        CancellationToken cancellationToken)
    {
        var data =
            await _context.Trips
                .AsNoTracking()
                .Include(
                    x => x.Customer)
                .Include(
                    x => x.Driver)
                .Include(
                    x => x.Truck)
                .OrderByDescending(
                    x =>
                        x.CreatedAt)
                .Take(10)
                .Select(
                    x =>
                        new DashboardRecentTripDto
                        {
                            TripId =
                                x.Id,

                            TripNumber =
                                x.TripNumber,

                            TruckNumber =
                                x.Truck.TruckNumber,

                            DriverName =
                                x.Driver.DriverName,

                            CustomerName =
                                x.Customer.CustomerName,

                            Revenue =
                                x.FreightAmount,

                            Status =
                                x.TripStatus
                                    .ToString()
                        })
                .ToListAsync(
                    cancellationToken);

        return Result<
            IReadOnlyCollection<
                DashboardRecentTripDto>>
            .Ok(data);
    }
}
