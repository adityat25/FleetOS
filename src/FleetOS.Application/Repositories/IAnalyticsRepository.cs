using FleetOS.Application.Features.Analytics.DTOs;

namespace FleetOS.Application.Repositories;

public interface IAnalyticsRepository
{
    Task<List<FuelConsumptionDto>> ListFuelConsumptionAsync(CancellationToken cancellationToken);

    Task<List<FuelCostDto>> ListFuelCostsAsync(CancellationToken cancellationToken);

    Task<List<TripProfitabilityDto>> ListTripProfitabilityAsync(CancellationToken cancellationToken);

    Task<List<DriverScoreDto>> ListDriverScoresAsync(CancellationToken cancellationToken);

    Task<decimal?> SumTripRevenueAsync(CancellationToken cancellationToken);

    Task<decimal?> AverageTripProfitMarginAsync(CancellationToken cancellationToken);

    Task<decimal?> SumTripDistanceAsync(CancellationToken cancellationToken);

    Task<decimal?> SumTripFuelAsync(CancellationToken cancellationToken);
}
