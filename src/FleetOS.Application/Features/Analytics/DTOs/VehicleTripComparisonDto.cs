using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Analytics.DTOs;

public sealed record BookingPeriod(DateOnly From, DateOnly Until);
public sealed record TripCostCategory(TripExpenseTypeEnum Category, decimal Amount);

public sealed record VehicleTripMetric(Guid VehicleId, string VehicleNumber, string? RegistrationNumber,
    int TripCount, decimal? Freight, decimal? Expenses, decimal? Profit, decimal? MarginPercent,
    int FuelTripCount, decimal? MatchedFuelCost, decimal? MatchedDistanceKm, decimal? FuelCostPerKm,
    IReadOnlyList<TripCostCategory> ExpenseCategories, decimal? DailyCrewPay = null, decimal? MonthlyCrewPay = null);

public sealed record VehicleTripComparisonDto(BookingPeriod Period, string DateBasis, string Currency,
    bool IncludesProfit, bool IncludesFuel, IReadOnlyList<VehicleTripMetric> Vehicles);

public sealed record VehicleTripComparisonQuery(BookingPeriod Period, Guid? VehicleId = null,
    VehicleTypeEnum? VehicleType = null, bool IncludeProfit = true, bool IncludeFuel = true,
    bool HighestFirst = false, int Limit = 50);
